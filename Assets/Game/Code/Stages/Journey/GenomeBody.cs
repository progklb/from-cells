using System.Collections.Generic;
using Core;
using Groundwork.Motion;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The player's body in the tide, built from its genome: one body length long, facing +Z, every part where
    /// the player placed it. The size class decides how each gene reads: a jointed body is a chain of segments
    /// with legs, claws and a tail fan. The same genes, read at a larger scale, which is the game's whole idea.
    /// Soft sizes are now drawn by <see cref="TideCell"/>, the flat cell of the pool; the lobed soft build
    /// below is no longer reached by the player and is kept only until it is removed.
    /// </summary>
    public sealed class GenomeBody : MonoBehaviour, ITideBody
    {
        sealed class Swing
        {
            public Transform Pivot;
            public Quaternion Rest;
            public Vector3 Axis;
            public float Phase, Amplitude, Rate;
            public bool Stroke;
        }

        sealed class Claw
        {
            public Transform Pivot, Upper, Lower;
            public Quaternion Rest;
            public float Side;
        }

        const int SoftLobes = 3;

        readonly List<Transform> _segments = new List<Transform>();
        readonly List<float> _segmentAlong = new List<float>();
        readonly List<Transform> _shells = new List<Transform>();
        readonly List<Vector3> _shellScales = new List<Vector3>();
        readonly List<Swing> _swings = new List<Swing>();
        readonly List<Claw> _claws = new List<Claw>();
        readonly List<Paint> _paints = new List<Paint>();
        readonly List<(Paint paint, Color colour)> _lights = new List<(Paint, Color)>();
        Genome _genome;
        SizeClass _size;
        Color _body, _accent;
        float _width, _segmentLength, _legLength, _t, _snap, _flash, _shownFlash, _pace;
        Spring _punch;

        public static GenomeBody Create(Transform parent, Genome genome, SizeClass size)
        {
            var go = new GameObject("GenomeBody");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<GenomeBody>();
            b._genome = genome;
            b._size = size;
            b.Build();
            return b;
        }

        public bool Jointed => _size.Jointed;

        public float PickHeight => 0.1f;

        /// <summary>How tall the body stands off the ground, in body lengths, legs included.</summary>
        public float Stance => MaxHalfHeight + (_legLength > 0f ? _legLength * 0.55f : 0.04f);

        float MaxHalfHeight
        {
            get
            {
                float h = 0f;
                for (int i = 0; i < 9; i++) h = Mathf.Max(h, HalfHeight(i / 8f));
                return h;
            }
        }

        public void Punch(float amount) => _punch.Velocity += amount * 6f;

        public void Flash(float amount) => _flash = Mathf.Max(_flash, amount);

        /// <summary>Lunges the claws or mandibles forward and closes them.</summary>
        public void Snap() => _snap = 1f;

        /// <summary>Half the width of the body at a point along it, in body lengths.</summary>
        public float HalfWidth(float along) => _width * 0.5f * _genome.GirthAt(along);

        public float HalfHeight(float along) => HalfWidth(along) * 0.62f;

        /// <summary>Where on the body a point in its own space lies: along it, on its back or flank, and which side.</summary>
        public (float along, float lift, int side) Locate(Vector3 local)
        {
            float along = Mathf.Clamp01(0.5f - local.z);
            float hw = Mathf.Max(0.001f, HalfWidth(along));
            int side = local.x >= 0f ? 1 : -1;
            float lift = Mathf.Abs(local.x) < hw * 0.4f ? 1f : 0f;
            return (along, lift, side);
        }

        /// <summary>The point on the body's skin for a gene's coordinates, in the body's own space, and the way out of it.</summary>
        public (Vector3 at, Vector3 normal) Surface(float along, float lift, int side)
        {
            if (along <= 0.04f) return (new Vector3(0f, 0f, 0.5f), Vector3.forward);
            if (along >= 0.96f) return (new Vector3(0f, 0f, -0.5f), Vector3.back);
            float z = 0.5f - along;
            float hw = HalfWidth(along), hh = HalfHeight(along);
            var flank = new Vector3(side * hw * 0.95f, 0f, z);
            var back = new Vector3(side * hw * 0.25f, hh * 0.92f, z);
            var normal = Vector3.Lerp(new Vector3(side, 0f, 0f), new Vector3(side * 0.25f, 1f, 0f), lift).normalized;
            return (Vector3.Lerp(flank, back, lift), normal);
        }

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
            float reach = Ease.OutCubic(_snap);
            foreach (var c in _claws)
            {
                c.Pivot.localRotation = Quaternion.AngleAxis(-c.Side * 28f * reach, Vector3.up) * c.Rest;
                float open = 24f * (1f - reach) + 3f;
                c.Upper.localRotation = Quaternion.Euler(0f, 0f, -open);
                c.Lower.localRotation = Quaternion.Euler(0f, 0f, open);
            }
            if (!_size.Jointed)
            {
                // A soft body breathes: each lobe swells a little out of step with the next.
                for (int i = 0; i < _shells.Count; i++)
                {
                    float w = 1f + Mathf.Sin(_t * 5f - i * 0.8f) * 0.05f;
                    _shells[i].localScale = Vector3.Scale(_shellScales[i], new Vector3(w, 1f, 2f - w));
                }
            }
            foreach (var (paint, colour) in _lights) paint.Glow(colour * (1.2f + Mathf.Sin(_t * 3f) * 0.4f));
            transform.localScale = Vector3.one * (1f + Mathf.Clamp(_punch.Value, -0.4f, 0.6f));

            if (!Mathf.Approximately(_flash, _shownFlash))
            {
                _shownFlash = _flash;
                foreach (var p in _paints) p.Flash(_flash);
            }
        }

        void PoseSegments()
        {
            if (!_size.Jointed) return;
            float heading = 0f;
            Vector3 joint = new Vector3(0f, 0f, 0.5f);
            for (int i = 0; i < _segments.Count; i++)
            {
                if (i > 0) heading += Mathf.Sin(_t * 6f - i * 0.9f) * 4f * (0.3f + _pace);
                var dir = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                var centre = joint - dir * _segmentLength * 0.5f;
                _segments[i].localPosition = centre;
                _segments[i].localRotation = Quaternion.Euler(0f, heading, 0f);
                joint -= dir * _segmentLength;
            }
        }

        // ---- Building ----------------------------------------------------------------------------

        void Build()
        {
            _body = _genome.Primary;
            _accent = _genome.Secondary;
            // Stretching the body makes it slimmer rather than longer: a body is always one length. Jointed
            // bodies are slimmer than cells, as a shrimp is slimmer than a droplet.
            float build = _size.Jointed ? 0.44f : 0.68f;
            _width = Mathf.Clamp(build * 1.1f / Mathf.Max(0.5f, _genome.Length), 0.2f, 0.9f);

            if (_size.Jointed) BuildSegments();
            else BuildLobes();
            PoseSegments();

            _legLength = 0f;
            if (_size.Jointed)
                foreach (var gene in _genome.Parts)
                    if (gene.Kind == PartKind.Cilia) _legLength = Mathf.Max(_legLength, 0.34f * gene.Size);

            foreach (var gene in _genome.Parts) Express(gene);
        }

        /// <summary>A soft body: overlapping lobes following the girth from nose to tail, all on one rigid frame.</summary>
        void BuildLobes()
        {
            var frame = new GameObject("Cell").transform;
            frame.SetParent(transform, false);
            _segments.Add(frame);
            _segmentAlong.Add(0.5f);
            _segmentLength = 1f;
            // Lobes overlap, and the first and last end exactly at the nose and the tail.
            float half = 0.95f / SoftLobes;
            for (int i = 0; i < SoftLobes; i++)
            {
                float z = SoftLobes == 1 ? 0f : Mathf.Lerp(0.5f - half, -0.5f + half, i / (float)(SoftLobes - 1));
                float along = 0.5f - z;
                var (lobe, paint) = Sculpt.Make("Lobe", frame, Mesh3D.Ball(), Materials.Creature, Shade(_body, 1f - along * 0.1f), true);
                lobe.transform.localPosition = new Vector3(0f, 0f, z);
                var scale = new Vector3(HalfWidth(along), HalfHeight(along), half * 1.03f);
                lobe.transform.localScale = scale;
                _shells.Add(lobe.transform);
                _shellScales.Add(scale);
                _paints.Add(paint);
            }
        }

        /// <summary>A jointed body: a chain of shell segments that sways as it swims.</summary>
        void BuildSegments()
        {
            int n = Mathf.Max(2, _size.Segments);
            _segmentLength = 1f / n;
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n;
                var seg = new GameObject("Segment" + i).transform;
                seg.SetParent(transform, false);
                var (shell, paint) = Sculpt.Make("Shell", seg, Mesh3D.Ball(), Materials.Creature, Shade(_body, 1f - along * 0.15f), true);
                var scale = new Vector3(HalfWidth(along), HalfHeight(along), _segmentLength * 0.8f);
                shell.transform.localScale = scale;
                _segments.Add(seg);
                _segmentAlong.Add(along);
                _shells.Add(shell.transform);
                _shellScales.Add(scale);
                _paints.Add(paint);
            }
        }

        /// <summary>The segment a point along the body belongs to, and that point in the segment's own space.</summary>
        (Transform host, Vector3 at) Host(Vector3 bodyPoint, float along)
        {
            if (!_size.Jointed) return (_segments[0], bodyPoint);
            int i = Mathf.Clamp(Mathf.FloorToInt(along * _segments.Count), 0, _segments.Count - 1);
            var local = bodyPoint;
            local.z -= 0.5f - _segmentAlong[i];
            return (_segments[i], local);
        }

        void Express(PartGene gene)
        {
            int copies = gene.Mirrored ? 2 : 1;
            for (int c = 0; c < copies; c++)
            {
                int side = c == 0 ? 1 : -1;
                var (point, normal) = Surface(gene.Along, gene.Lift, gene.Mirrored ? side : 0);
                var (host, at) = Host(point, gene.Along);
                float k = Mathf.Clamp(gene.Size, 0.5f, 2f);
                switch (gene.Kind)
                {
                    case PartKind.Filter: Fringe(host, at, normal, 5, 0.11f * k, 0.018f); break;
                    case PartKind.Jaw: Jaws(host, at, gene, k); break;
                    case PartKind.Flagellum: Tail(host, at, normal, gene, k); break;
                    case PartKind.Cilia: Cilia(host, at, gene, side, k); break;
                    case PartKind.Spike: Spine(host, at, normal, k); break;
                    case PartKind.Eyespot: Eye(host, at, normal, gene, k); break;
                    case PartKind.Toxin: Gland(host, at, normal, k); break;
                    case PartKind.Shell: Plate(host, at, gene, side, k); break;
                    case PartKind.Fuzz: Fringe(host, at, normal, 7, 0.08f * k, 0.012f, 70f); break;
                    case PartKind.Lure: Lure(host, at, normal, k); break;
                    case PartKind.Jet: Jet(host, at, normal, k); break;
                }
                if (!gene.Mirrored) break;
            }
        }

        // ---- Parts -------------------------------------------------------------------------------

        void Fringe(Transform host, Vector3 at, Vector3 normal, int count, float length, float thickness, float spread = 45f)
        {
            var basis = Quaternion.FromToRotation(Vector3.up, normal);
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * 360f;
                var dir = basis * (Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(spread * 0.5f, 0f, 0f) * Vector3.up);
                var pivot = Limb("Hair", host, at, dir, length, thickness, _accent);
                _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.Cross(dir, normal).normalized + Vector3.right * 0.001f, Phase = i * 1.1f, Amplitude = 22f, Rate = 9f });
            }
        }

        void Jaws(Transform host, Vector3 at, PartGene gene, float k)
        {
            // Jaws always come as a pair, either side of where they were placed.
            float along = Mathf.Clamp(gene.Along, 0.05f, 0.95f);
            float spread = HalfWidth(along) * (_size.Jointed ? 0.55f : 0.35f);
            for (int s = -1; s <= 1; s += 2)
            {
                var root = at + new Vector3(s * spread, -0.02f, 0f);
                var dir = new Vector3(s * 0.55f, -0.05f, 1f).normalized;
                if (gene.Along > 0.5f) dir.z = -dir.z;
                float arm = _size.Jointed ? 0.24f * k : 0.03f;
                var pivot = Limb("Arm", host, root, dir, arm, _size.Jointed ? 0.06f : 0.02f, _accent);
                var hand = new GameObject("Hand").transform;
                hand.SetParent(pivot, false);
                hand.localPosition = Vector3.up * arm;
                float finger = (_size.Jointed ? 0.2f : 0.12f) * k;
                var upper = Cone("Finger", hand, Vector3.zero, Vector3.up, finger, finger * 0.6f, _accent);
                var lower = Cone("Finger", hand, Vector3.zero, Vector3.up, finger * 0.8f, finger * 0.5f, _accent);
                _claws.Add(new Claw { Pivot = pivot, Rest = pivot.localRotation, Side = s, Upper = upper, Lower = lower });
            }
        }

        void Tail(Transform host, Vector3 at, Vector3 normal, PartGene gene, float k)
        {
            if (_size.Jointed && gene.Along > 0.8f)
            {
                // A tail whip on a jointed body opens into a fan of fins.
                var holder = new GameObject("Fan").transform;
                holder.SetParent(host, false);
                holder.localPosition = at;
                holder.localScale = new Vector3(1f, 0.3f, 1f);
                for (int i = 0; i < 5; i++)
                {
                    float a = Mathf.Lerp(-42f, 42f, i / 4f) * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                    var pivot = Cone("Fin", holder, Vector3.zero, dir, 0.22f * k, 0.15f * k, _accent);
                    _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.right, Phase = i * 0.4f, Amplitude = 6f, Rate = 6f, Stroke = true });
                }
                return;
            }
            if (_size.Jointed && gene.Along < 0.2f)
            {
                // At the head, a whip reads as a pair of long antennae.
                for (int s = -1; s <= 1; s += 2)
                {
                    var dir = new Vector3(s * 0.35f, 0.25f, 1f).normalized;
                    var pivot = Limb("Antenna", host, at + new Vector3(s * 0.03f, 0.03f, 0f), dir, 0.7f * k, 0.018f, _accent);
                    _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.up, Phase = s, Amplitude = 9f, Rate = 2.5f });
                }
                return;
            }
            // A whip: three links, each swinging a little behind the last.
            Transform parent = host;
            Vector3 root = at;
            var whipDir = gene.Along >= 0.5f ? Vector3.back : normal;
            float link = 0.17f * k;
            for (int i = 0; i < 3; i++)
            {
                var pivot = Limb("Whip", parent, root, i == 0 ? whipDir : Vector3.up, link, 0.025f * (1f - i * 0.25f), _accent);
                if (i > 0) pivot.localRotation = Quaternion.identity;
                _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = i == 0 ? Vector3.Cross(whipDir, Vector3.up).normalized : Vector3.forward, Phase = -i * 1.1f, Amplitude = 22f + i * 8f, Rate = 8f, Stroke = true });
                var end = new GameObject("Link").transform;
                end.SetParent(pivot, false);
                end.localPosition = Vector3.up * link;
                parent = end;
                root = Vector3.zero;
            }
        }

        void Cilia(Transform host, Vector3 at, PartGene gene, int side, float k)
        {
            if (_size.Jointed)
            {
                // On a jointed body a cilia row is a leg: rowing in water, walking on land.
                var root = new Vector3(at.x * 0.35f, -HalfHeight(gene.Along) * 0.3f, at.z);
                var dir = new Vector3(side * 1f, -1.1f, 0.15f).normalized;
                var pivot = Limb("Leg", host, root, dir, _legLength, 0.032f, _accent);
                _swings.Add(new Swing
                {
                    Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.up, Stroke = true,
                    Phase = gene.Along * 6f + (side > 0 ? Mathf.PI : 0f), Amplitude = 30f, Rate = 7f,
                });
                return;
            }
            for (int i = -1; i <= 1; i++)
            {
                var root = at + new Vector3(0f, 0f, i * 0.06f);
                var dir = new Vector3(side, 0.1f, -0.25f).normalized;
                var pivot = Limb("Cilium", host, root, dir, 0.14f * k, 0.016f, _accent);
                _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.up, Phase = i * 1.2f + gene.Along * 4f, Amplitude = 34f, Rate = 11f, Stroke = true });
            }
        }

        void Spine(Transform host, Vector3 at, Vector3 normal, float k)
        {
            var dir = (normal + Vector3.back * 0.45f).normalized;
            var pivot = Cone("Spine", host, at, dir, 0.3f * k, 0.06f * k, _accent);
            _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.up, Phase = at.z * 9f, Amplitude = 3f, Rate = 2f });
        }

        void Eye(Transform host, Vector3 at, Vector3 normal, PartGene gene, float k)
        {
            if (!_size.Jointed)
            {
                // A soft body's eyespot is a lens of glowing pigment.
                var (spot, paint) = Sculpt.Make("Eyespot", host, Mesh3D.Ball(), Materials.Creature, Palette.Amber);
                spot.transform.localPosition = at;
                spot.transform.localScale = Vector3.one * 0.035f * k;
                _lights.Add((paint, Palette.Amber * 0.6f));
                _paints.Add(paint);
                return;
            }
            var dark = Shade(Palette.Void, 0.6f);
            Transform eyeHost = host;
            var eyeAt = at;
            if (gene.Along < 0.3f)
            {
                var stalk = Limb("Stalk", host, at, (normal + Vector3.up + Vector3.forward * 0.4f).normalized, 0.14f * k, 0.035f, Shade(_accent, 0.8f));
                var tip = new GameObject("Tip").transform;
                tip.SetParent(stalk, false);
                tip.localPosition = Vector3.up * 0.14f * k;
                eyeHost = tip;
                eyeAt = Vector3.zero;
            }
            var (eye, eyePaint) = Sculpt.Make("Eye", eyeHost, Mesh3D.Ball(), Materials.Creature, dark);
            eye.transform.localPosition = eyeAt;
            eye.transform.localScale = Vector3.one * 0.035f * k;
            _paints.Add(eyePaint);
        }

        void Gland(Transform host, Vector3 at, Vector3 normal, float k)
        {
            var (bulb, paint) = Sculpt.Make("Gland", host, Mesh3D.Ball(), Materials.Creature, Palette.Violet);
            bulb.transform.localPosition = at + normal * 0.04f;
            bulb.transform.localScale = new Vector3(0.07f, 0.055f, 0.08f) * k;
            _lights.Add((paint, Palette.Violet * 0.35f));
            _paints.Add(paint);
        }

        void Plate(Transform host, Vector3 at, PartGene gene, int side, float k)
        {
            // A carapace plate over the back at that point, offset to one side when grown as a pair.
            float hw = HalfWidth(gene.Along), hh = HalfHeight(gene.Along);
            var (plate, paint) = Sculpt.Make("Plate", host, Mesh3D.Ball(), Materials.Creature, Shade(_accent, 0.8f), true);
            plate.transform.localPosition = new Vector3(side * hw * 0.35f * (gene.Mirrored ? 1f : 0f), hh * 0.72f, at.z);
            plate.transform.localScale = new Vector3(hw * (gene.Mirrored ? 0.65f : 1.05f), hh * 0.35f, (_size.Jointed ? _segmentLength * 0.6f : 0.18f) * k);
            _paints.Add(paint);
        }

        void Lure(Transform host, Vector3 at, Vector3 normal, float k)
        {
            var dir = (normal + Vector3.up + Vector3.forward * 0.8f).normalized;
            var stalk = Limb("Stalk", host, at, dir, 0.3f * k, 0.02f, _accent);
            _swings.Add(new Swing { Pivot = stalk, Rest = stalk.localRotation, Axis = Vector3.right, Phase = 0f, Amplitude = 8f, Rate = 2.2f });
            var tip = new GameObject("Tip").transform;
            tip.SetParent(stalk, false);
            tip.localPosition = Vector3.up * 0.3f * k;
            var (bulb, paint) = Sculpt.Make("Light", tip, Mesh3D.Ball(), Materials.Creature, Palette.LumenFood);
            bulb.transform.localScale = Vector3.one * 0.04f * k;
            _lights.Add((paint, Palette.LumenFood));
            _paints.Add(paint);
        }

        void Jet(Transform host, Vector3 at, Vector3 normal, float k)
        {
            // A siphon: a short flared tube that opens backwards.
            var dir = (Vector3.back + normal * 0.3f).normalized;
            Cone("Siphon", host, at - dir * 0.1f * k, -dir, 0.14f * k, 0.13f * k, Shade(_accent, 0.9f));
        }

        // ---- Helpers -----------------------------------------------------------------------------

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
