using System;
using System.Collections.Generic;
using Groundwork.Motion;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The land-stage expression of a genome, and the reason any body can walk. The body is a
    /// low-poly tube around a spine that follows the head. Legs plant their feet in the world and step
    /// when left behind. Nothing here knows how many legs there are, or where you put them.
    /// </summary>
    public sealed class CreatureRig : MonoBehaviour
    {
        const int Nodes = 9;
        const int Sides = 7;
        const float BodyLength = 2.3f;
        const float BodyRadius = 0.52f;

        /// <summary>A coordinate frame on the spine.</summary>
        public struct SpineFrame
        {
            public Vector3 Center, Forward, Right, Up;
            public float Radius;
        }

        sealed class Leg
        {
            public float Along, Side, Length;
            public int Group;
            public Vector3 Foot, StepFrom, StepTo;
            /// <summary>The solved joints, kept for the skeleton view.</summary>
            public Vector3 Hip, Knee;
            public float StepT = 1f;
            public Transform Thigh, Shin, FootBlock;
        }

        sealed class Tail
        {
            public PartGene Gene;
            public float Side;
            public Vector3[] Points;
            public Transform[] Segments;
            public float SegmentLength;
        }

        sealed class Mounted
        {
            public PartGene Gene;
            public float Side;
            public Transform Holder;
        }

        readonly Vector3[] _spine = new Vector3[Nodes];
        readonly List<Leg> _legs = new List<Leg>();
        readonly List<Tail> _tails = new List<Tail>();
        readonly List<Mounted> _mounted = new List<Mounted>();
        readonly List<(Transform t, float sign)> _jaws = new List<(Transform, float)>();
        readonly List<(Paint p, Color c)> _glowers = new List<(Paint, Color)>();
        readonly SpineFrame[] _frames = new SpineFrame[Nodes];

        Genome _genome;
        IGround _ground;
        Mesh _bodyMesh;
        Vector3[] _verts;
        Vector3[] _normals;
        Paint _bodyPaint;
        Transform _partsRoot;
        Spring _jawSnap;
        Spring _squash;
        float _scale = 1f, _segment, _ride, _gaitPhase, _flash, _maxLegLength;

        public float Scale => _scale;
        public bool Legless => _legs.Count == 0;
        public Vector3 Head => _frames[0].Center;
        public float RideHeight => _ride;

        /// <summary>Raised when a foot lands; the player's rig uses this for dust and footfalls.</summary>
        public event Action<Vector3> FootPlanted;

        public static CreatureRig Create(Transform parent, Genome genome, IGround ground, float scale, Vector3 at, Vector3 facing)
        {
            var go = new GameObject("CreatureRig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CreatureRig>();
            rig.Rebuild(genome, ground, scale, at, facing);
            return rig;
        }

        public void Rebuild(Genome genome, IGround ground, float scale, Vector3 at, Vector3 facing)
        {
            _genome = genome;
            _ground = ground;
            _scale = scale;
            if (_partsRoot != null) Destroy(_partsRoot.gameObject);
            _partsRoot = new GameObject("Parts").transform;
            _partsRoot.SetParent(transform, false);
            _legs.Clear();
            _tails.Clear();
            _mounted.Clear();
            _jaws.Clear();
            _glowers.Clear();
            if (_bodyMesh != null) Destroy(_bodyMesh);

            _segment = BodyLength * genome.Length * scale / (Nodes - 1);
            _maxLegLength = 0f;
            foreach (var gene in genome.Parts) if (gene.Kind == PartKind.Cilia) _maxLegLength = Mathf.Max(_maxLegLength, LegLength(gene));
            _ride = _maxLegLength > 0f ? _maxLegLength * 0.72f : BodyRadius * scale * 0.8f;

            BuildBodyMesh();
            foreach (var gene in genome.Parts) BuildGene(gene);

            Vector3 f = facing.sqrMagnitude > 0.01f ? facing.normalized : Vector3.forward;
            for (int i = 0; i < Nodes; i++)
            {
                Vector3 p = at - f * (_segment * i);
                p.y = _ground.Height(p.x, p.z) + _ride;
                _spine[i] = p;
            }
            UpdateFrames(0f);
            SettleLimbs();
            RefreshBody();
            UpdateMounted();
        }

        float LegLength(PartGene gene) => 1.25f * _scale * Mathf.Sqrt(gene.Size);

        // ---- Construction -----------------------------------------------------------------

        void BuildBodyMesh()
        {
            _bodyMesh = new Mesh { name = "Body" };
            _bodyMesh.MarkDynamic();
            int count = Nodes * (Sides + 1) + 2;
            _verts = new Vector3[count];
            _normals = new Vector3[count];
            var colors = new Color[count];
            var tris = new List<int>();

            Color top = _genome.Primary;
            Color belly = Color.Lerp(_genome.Primary, _genome.Secondary, 0.65f);
            for (int r = 0; r < Nodes; r++)
            {
                float shade = r % 2 == 0 ? 1f : 0.92f;
                for (int s = 0; s <= Sides; s++)
                {
                    float a = s / (float)Sides * Mathf.PI * 2f;
                    Color c = Color.Lerp(belly, top, Mathf.Clamp01(Mathf.Sin(a) * 1.5f + 0.5f));
                    colors[r * (Sides + 1) + s] = Palette.Darken(c, shade).linear;
                }
            }
            int nose = count - 2, rump = count - 1;
            colors[nose] = top.linear;
            colors[rump] = Palette.Darken(top, 0.9f).linear;

            for (int r = 0; r < Nodes - 1; r++)
            for (int s = 0; s < Sides; s++)
            {
                int a = r * (Sides + 1) + s, b = a + Sides + 1;
                tris.Add(a); tris.Add(b); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
            }
            for (int s = 0; s < Sides; s++)
            {
                tris.Add(nose); tris.Add(s); tris.Add(s + 1);
                int last = (Nodes - 1) * (Sides + 1) + s;
                tris.Add(rump); tris.Add(last + 1); tris.Add(last);
            }

            _bodyMesh.vertices = _verts;
            _bodyMesh.normals = _normals;
            _bodyMesh.colors = colors;
            _bodyMesh.SetTriangles(tris, 0);
            _bodyMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);

            var (_, paint) = Sculpt.Make("Body", _partsRoot, _bodyMesh, Materials.Flat, Color.white, castShadow: true);
            _bodyPaint = paint;
        }

        void BuildGene(PartGene gene)
        {
            switch (gene.Kind)
            {
                case PartKind.Cilia:
                    AddLeg(gene, 1f);
                    AddLeg(gene, -1f);
                    break;
                case PartKind.Flagellum:
                    AddTail(gene, 1f);
                    if (gene.Mirrored) AddTail(gene, -1f);
                    break;
                default:
                    AddMounted(gene, 1f);
                    if (gene.Mirrored) AddMounted(gene, -1f);
                    break;
            }
        }

        void AddLeg(PartGene gene, float side)
        {
            float len = LegLength(gene);
            int pair = _legs.Count / 2;
            var leg = new Leg
            {
                Along = gene.Along,
                Side = side,
                Length = len,
                // Diagonal gait: opposite legs of neighbouring pairs step together.
                Group = (pair + (side > 0f ? 0 : 1)) % 2,
            };
            Color c = Color.Lerp(_genome.Primary, _genome.Secondary, 0.3f);
            leg.Thigh = Limb(c, "Thigh");
            leg.Shin = Limb(Palette.Darken(c, 0.85f), "Shin");
            var (foot, _) = Sculpt.Make("Foot", _partsRoot, Mesh3D.Box(), Materials.Flat, Palette.Darken(c, 0.7f), castShadow: true);
            foot.transform.localScale = new Vector3(0.24f, 0.1f, 0.34f) * _scale;
            leg.FootBlock = foot.transform;
            _legs.Add(leg);
        }

        Transform Limb(Color c, string name)
        {
            var (go, _) = Sculpt.Make(name, _partsRoot, Mesh3D.Limb(), Materials.Flat, c, castShadow: true);
            return go.transform;
        }

        void AddTail(PartGene gene, float side)
        {
            const int count = 6;
            var tail = new Tail
            {
                Gene = gene,
                Side = side,
                Points = new Vector3[count + 1],
                Segments = new Transform[count],
                SegmentLength = 0.3f * _scale * gene.Size,
            };
            for (int i = 0; i < count; i++) tail.Segments[i] = Limb(Color.Lerp(_genome.Primary, _genome.Secondary, i / (float)count * 0.6f), "Tail");
            _tails.Add(tail);
        }

        void AddMounted(PartGene gene, float side)
        {
            var holder = new GameObject(gene.Kind.ToString()).transform;
            holder.SetParent(_partsRoot, false);
            holder.localScale = Vector3.one * _scale * gene.Size;
            _mounted.Add(new Mounted { Gene = gene, Side = side, Holder = holder });

            Color accent = _genome.Secondary;
            Color main = _genome.Primary;
            switch (gene.Kind)
            {
                case PartKind.Filter:
                    Piece(holder, Mesh3D.Cone(), accent, new Vector3(0f, -0.05f, 0f), new Vector3(0.62f, 0.36f, 0.5f));
                    break;
                case PartKind.Jaw:
                {
                    Color bone = Color.Lerp(accent, Palette.PaleStone, 0.5f);
                    var upper = Piece(holder, Mesh3D.Cone(), bone, Vector3.zero, new Vector3(0.5f, 0.75f, 0.2f)).t;
                    var lower = Piece(holder, Mesh3D.Cone(), bone, Vector3.zero, new Vector3(0.45f, 0.66f, 0.2f)).t;
                    _jaws.Add((upper, 1f));
                    _jaws.Add((lower, -1f));
                    break;
                }
                case PartKind.Spike:
                    Piece(holder, Mesh3D.Cone(), Color.Lerp(accent, Palette.PaleStone, 0.6f), Vector3.zero, new Vector3(0.26f, 0.8f, 0.26f));
                    break;
                case PartKind.Eyespot:
                {
                    Piece(holder, Mesh3D.Ball(), Palette.Void, new Vector3(0f, 0.02f, 0f), Vector3.one * 0.085f);
                    var (_, glint) = Piece(holder, Mesh3D.Ball(), Palette.Accent, new Vector3(0f, 0.085f, 0f), Vector3.one * 0.03f);
                    glint.Glow(Palette.Accent * 0.9f);
                    break;
                }
                case PartKind.Toxin:
                {
                    Color toxin = new Color(0.62f, 0.86f, 0.28f);
                    var (_, p) = Piece(holder, Mesh3D.Ball(), toxin, new Vector3(0f, 0.08f, 0f), Vector3.one * 0.22f);
                    _glowers.Add((p, toxin));
                    break;
                }
                case PartKind.Shell:
                    Piece(holder, Mesh3D.Box(), Color.Lerp(accent, Palette.Stone, 0.55f), new Vector3(0f, 0.02f, 0f), new Vector3(0.62f, 0.14f, 0.7f));
                    break;
                case PartKind.Fuzz:
                {
                    Color fur = Color.Lerp(main, Palette.PaleStone, 0.55f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f;
                        Vector3 off = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.2f;
                        var t = Piece(holder, Mesh3D.Cone(), fur, off, new Vector3(0.13f, 0.34f, 0.13f)).t;
                        t.localRotation = Quaternion.Euler(off.z * 90f, 0f, -off.x * 90f);
                    }
                    break;
                }
                case PartKind.Jet:
                {
                    Piece(holder, Mesh3D.Ball(), Color.Lerp(main, Palette.PaleStone, 0.35f), new Vector3(0f, 0.05f, 0f), new Vector3(0.2f, 0.14f, 0.2f));
                    var (_, p) = Piece(holder, Mesh3D.Cone(), Color.Lerp(accent, Palette.PaleStone, 0.3f), new Vector3(0f, 0.1f, 0f), new Vector3(0.16f, 0.22f, 0.16f));
                    _glowers.Add((p, Palette.Accent * 0.5f));
                    break;
                }
                case PartKind.Lure:
                {
                    Piece(holder, Mesh3D.Limb(), main, Vector3.zero, new Vector3(0.09f, 0.7f, 0.09f));
                    var (_, p) = Piece(holder, Mesh3D.Ball(), accent, new Vector3(0f, 0.78f, 0f), Vector3.one * 0.13f);
                    _glowers.Add((p, accent));
                    break;
                }
            }
        }

        (Transform t, Paint p) Piece(Transform parent, Mesh mesh, Color tint, Vector3 pos, Vector3 scale)
        {
            var (go, paint) = Sculpt.Make("Piece", parent, mesh, Materials.Flat, tint, castShadow: true);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            return (go.transform, paint);
        }

        // ---- Per-frame pose ---------------------------------------------------------------

        /// <summary>Moves the head to position (xz) facing forward. The rest of the body follows.</summary>
        public void Drive(Vector3 position, Vector3 forward, float speed, float lift, float dt)
        {
            float speed01 = Mathf.Clamp01(speed / (6f * _scale));
            _gaitPhase += speed * dt * 3.2f / Mathf.Max(0.4f, _scale);
            float bob = Mathf.Sin(_gaitPhase * 2f) * 0.05f * _scale * speed01;

            _spine[0] = new Vector3(position.x, _ground.Height(position.x, position.z) + _ride + lift + bob, position.z);
            for (int i = 1; i < Nodes; i++)
            {
                Vector3 d = _spine[i] - _spine[i - 1];
                d.y = 0f;
                if (d.sqrMagnitude < 1e-5f) d = -forward;
                Vector3 p = _spine[i - 1] + d.normalized * _segment;
                float groundY = _ground.Height(p.x, p.z) + _ride + lift * (1f - i / (float)Nodes);
                p.y = Mathf.Lerp(_spine[i].y, groundY, 1f - Mathf.Exp(-dt * 10f));
                _spine[i] = p;
            }

            UpdateFrames(speed01);
            RefreshBody();
            UpdateLegs(speed, dt);
            UpdateTails(speed01, dt);
            UpdateMounted();
            AnimateDetails(dt);
            if (SkeletonOverlay.On) DrawSkeleton();
        }

        void UpdateFrames(float speed01)
        {
            // Legless bodies drive by undulating, so the wave grows with speed.
            float slither = Legless ? (0.08f + speed01 * 0.3f) * _scale : 0f;
            for (int i = 0; i < Nodes; i++)
            {
                Vector3 a = _spine[Mathf.Max(0, i - 1)];
                Vector3 b = _spine[Mathf.Min(Nodes - 1, i + 1)];
                Vector3 f = (a - b).normalized;
                if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
                Vector3 u = Vector3.Cross(f, r);
                float t = i / (float)(Nodes - 1);
                float wave = Mathf.Sin(_gaitPhase * 1.6f - t * 6f) * slither * Mathf.SmoothStep(0.2f, 1f, t);
                float squash = 1f + _squash.Value * 0.3f;
                _frames[i] = new SpineFrame
                {
                    Center = _spine[i] + r * wave,
                    Forward = f,
                    Right = r,
                    Up = u,
                    Radius = BodyRadius * _scale * _genome.GirthAt(t) * squash * EndTaper(t),
                };
            }
        }

        static float EndTaper(float t)
        {
            float e = (t - 0.5f) * 2f;
            return Mathf.Lerp(1f, 0.42f, e * e * e * e);
        }

        /// <summary>Interpolated frame at any point along the spine.</summary>
        public SpineFrame Sample(float along)
        {
            float x = Mathf.Clamp01(along) * (Nodes - 1);
            int i = Mathf.Min((int)x, Nodes - 2);
            float k = x - i;
            var a = _frames[i];
            var b = _frames[i + 1];
            return new SpineFrame
            {
                Center = Vector3.Lerp(a.Center, b.Center, k),
                Forward = Vector3.Lerp(a.Forward, b.Forward, k).normalized,
                Right = Vector3.Lerp(a.Right, b.Right, k).normalized,
                Up = Vector3.Lerp(a.Up, b.Up, k).normalized,
                Radius = Mathf.Lerp(a.Radius, b.Radius, k),
            };
        }

        void RefreshBody()
        {
            for (int r = 0; r < Nodes; r++)
            {
                var f = _frames[r];
                for (int s = 0; s <= Sides; s++)
                {
                    float a = s / (float)Sides * Mathf.PI * 2f;
                    Vector3 n = f.Right * Mathf.Cos(a) + f.Up * Mathf.Sin(a);
                    int v = r * (Sides + 1) + s;
                    _verts[v] = f.Center + n * f.Radius;
                    _normals[v] = n;
                }
            }
            int nose = _verts.Length - 2, rump = _verts.Length - 1;
            _verts[nose] = _frames[0].Center + _frames[0].Forward * _frames[0].Radius;
            _normals[nose] = _frames[0].Forward;
            _verts[rump] = _frames[Nodes - 1].Center - _frames[Nodes - 1].Forward * _frames[Nodes - 1].Radius;
            _normals[rump] = -_frames[Nodes - 1].Forward;
            _bodyMesh.vertices = _verts;
            _bodyMesh.normals = _normals;
        }

        void SettleLimbs()
        {
            foreach (var leg in _legs)
            {
                leg.Foot = RestFor(leg, 0f, out _);
                leg.StepT = 1f;
                SolveLeg(leg);
            }
            foreach (var tail in _tails)
            {
                AttachPoint(tail.Gene, tail.Side, out Vector3 p, out Vector3 outward);
                for (int i = 0; i < tail.Points.Length; i++) tail.Points[i] = p + outward * (tail.SegmentLength * i);
            }
        }

        Vector3 RestFor(Leg leg, float speed, out SpineFrame frame)
        {
            frame = Sample(leg.Along);
            Vector3 p = frame.Center + frame.Right * (leg.Side * (frame.Radius + leg.Length * 0.42f)) + frame.Forward * (speed * 0.14f);
            p.y = _ground.Height(p.x, p.z);
            return p;
        }

        void UpdateLegs(float speed, float dt)
        {
            float stepTime = Mathf.Lerp(0.26f, 0.13f, Mathf.Clamp01(speed / (8f * _scale)));
            foreach (var leg in _legs)
            {
                Vector3 rest = RestFor(leg, speed, out _);
                if (leg.StepT >= 1f)
                {
                    float limit = leg.Length * (speed > 0.2f ? 0.62f : 0.32f);
                    if (Vector3.Distance(leg.Foot, rest) > limit && !GroupIsStepping(1 - leg.Group))
                    {
                        leg.StepFrom = leg.Foot;
                        leg.StepT = 0f;
                    }
                }
                else
                {
                    leg.StepT += dt / stepTime;
                    float t = Mathf.Clamp01(leg.StepT);
                    float eased = Mathf.SmoothStep(0f, 1f, t);
                    leg.Foot = Vector3.Lerp(leg.StepFrom, rest, eased) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * leg.Length * 0.32f);
                    if (leg.StepT >= 1f) FootPlanted?.Invoke(rest);
                }
                SolveLeg(leg);
            }
        }

        bool GroupIsStepping(int group)
        {
            foreach (var l in _legs) if (l.Group == group && l.StepT < 1f) return true;
            return false;
        }

        /// <summary>Two-bone IK. The knee bends outward and upward, so that it never reads as broken.</summary>
        void SolveLeg(Leg leg)
        {
            var frame = Sample(leg.Along);
            Vector3 hip = frame.Center + frame.Right * (leg.Side * frame.Radius * 0.75f) - frame.Up * (frame.Radius * 0.2f);
            float upper = leg.Length * 0.55f, lower = leg.Length * 0.6f;
            Vector3 toFoot = leg.Foot - hip;
            float dist = Mathf.Clamp(toFoot.magnitude, 0.01f, upper + lower - 0.01f);
            Vector3 dir = toFoot.normalized;
            float a = (upper * upper - lower * lower + dist * dist) / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, upper * upper - a * a));
            Vector3 bend = Vector3.ProjectOnPlane(frame.Right * leg.Side + Vector3.up * 0.8f, dir).normalized;
            Vector3 knee = hip + dir * a + bend * h;
            Vector3 foot = hip + dir * dist;

            float width = 0.2f * _scale;
            leg.Hip = hip;
            leg.Knee = knee;
            Place(leg.Thigh, hip, knee, width * 1.25f);
            Place(leg.Shin, knee, foot, width);
            leg.FootBlock.position = foot + Vector3.up * 0.04f;
            leg.FootBlock.rotation = Quaternion.LookRotation(frame.Forward, Vector3.up);
        }

        /// <summary>
        /// The debug view of this body: the follow-the-head spine nodes (grey) and the smoothed frames the
        /// skin is built on (cyan, with their width in green); each leg's hip, knee and foot from the IK
        /// (orange), its resting target, and the step in flight (red); tail chains (violet); and where each
        /// mounted part is tied to the spine (green).
        /// </summary>
        void DrawSkeleton()
        {
            float joint = 0.05f * _scale;
            for (int i = 0; i < Nodes; i++)
            {
                var f = _frames[i];
                if (i > 0)
                {
                    SkeletonOverlay.Line(_spine[i - 1], _spine[i], SkeletonOverlay.Rest);
                    SkeletonOverlay.Line(_frames[i - 1].Center, f.Center, SkeletonOverlay.Bone);
                }
                SkeletonOverlay.Joint3D(f.Center, i == 0 ? joint * 1.8f : joint, SkeletonOverlay.Bone);
                SkeletonOverlay.Line(f.Center - f.Right * f.Radius, f.Center + f.Right * f.Radius, SkeletonOverlay.Anchor * new Color(1f, 1f, 1f, 0.5f));
            }

            foreach (var leg in _legs)
            {
                SkeletonOverlay.Line(Sample(leg.Along).Center, leg.Hip, SkeletonOverlay.Anchor);
                SkeletonOverlay.Line(leg.Hip, leg.Knee, SkeletonOverlay.Limb);
                SkeletonOverlay.Line(leg.Knee, leg.Foot, SkeletonOverlay.Limb);
                SkeletonOverlay.Joint3D(leg.Hip, joint, SkeletonOverlay.Limb);
                SkeletonOverlay.Joint3D(leg.Knee, joint, SkeletonOverlay.Limb);
                SkeletonOverlay.Joint3D(leg.Foot, joint * 1.3f, leg.StepT < 1f ? SkeletonOverlay.Tip : SkeletonOverlay.Limb);
                Vector3 rest = RestFor(leg, 0f, out _);
                SkeletonOverlay.Joint3D(rest, joint * 0.8f, SkeletonOverlay.Rest);
                if (leg.StepT < 1f) SkeletonOverlay.Line(leg.StepFrom, leg.Foot, SkeletonOverlay.Tip);
            }

            foreach (var tail in _tails)
            {
                SkeletonOverlay.Polyline(tail.Points, SkeletonOverlay.Chain);
                foreach (var p in tail.Points) SkeletonOverlay.Joint3D(p, joint * 0.7f, SkeletonOverlay.Chain);
            }

            foreach (var m in _mounted)
            {
                if (m.Holder == null) continue;
                SkeletonOverlay.Line(Sample(m.Gene.Along).Center, m.Holder.position, SkeletonOverlay.Anchor);
            }
        }

        static void Place(Transform limb, Vector3 from, Vector3 to, float width)
        {
            Vector3 d = to - from;
            float length = d.magnitude;
            limb.position = from;
            limb.rotation = length > 1e-4f ? Quaternion.FromToRotation(Vector3.up, d / length) : Quaternion.identity;
            limb.localScale = new Vector3(width, length, width);
        }

        void UpdateTails(float speed01, float dt)
        {
            foreach (var tail in _tails)
            {
                AttachPoint(tail.Gene, tail.Side, out Vector3 root, out Vector3 outward);
                tail.Points[0] = root;
                for (int i = 1; i < tail.Points.Length; i++)
                {
                    Vector3 prev = tail.Points[i - 1];
                    Vector3 p = tail.Points[i];
                    // Lazily hangs behind its parent, with a swish that travels to the tip.
                    Vector3 side = Vector3.Cross(Vector3.up, outward).normalized;
                    float swish = Mathf.Sin(Time.time * (2f + speed01 * 5f) - i * 0.7f) * (0.06f + speed01 * 0.1f) * i;
                    Vector3 target = prev + (outward + side * swish + Vector3.down * 0.12f * i).normalized * tail.SegmentLength;
                    p = Vector3.Lerp(p, target, 1f - Mathf.Exp(-dt * 14f));
                    tail.Points[i] = prev + (p - prev).normalized * tail.SegmentLength;
                    Vector3 floor = tail.Points[i];
                    float y = _ground.Height(floor.x, floor.z) + 0.06f;
                    if (floor.y < y) tail.Points[i] = new Vector3(floor.x, y, floor.z);
                }
                for (int i = 0; i < tail.Segments.Length; i++)
                {
                    float w = Mathf.Lerp(0.3f, 0.06f, i / (float)tail.Segments.Length) * _scale * tail.Gene.Size;
                    Place(tail.Segments[i], tail.Points[i], tail.Points[i + 1], w);
                }
            }
        }

        /// <summary>Where a gene sits on the live body, and which way is "out".</summary>
        void AttachPoint(PartGene gene, float side, out Vector3 point, out Vector3 outward)
        {
            var f = Sample(gene.Along);
            if (!gene.Mirrored && gene.Along < 0.02f)
            {
                outward = f.Forward;
                point = f.Center + f.Forward * f.Radius * 0.85f;
                return;
            }
            if (!gene.Mirrored && gene.Along > 0.98f)
            {
                outward = -f.Forward;
                point = f.Center - f.Forward * f.Radius * 0.85f;
                return;
            }
            float lift = gene.Mirrored ? gene.Lift : 1f;
            float a = lift * Mathf.PI * 0.5f;
            outward = (f.Right * (side * Mathf.Cos(a)) + f.Up * Mathf.Sin(a)).normalized;
            point = f.Center + outward * f.Radius * 0.9f;
        }

        void UpdateMounted()
        {
            foreach (var m in _mounted)
            {
                AttachPoint(m.Gene, m.Side, out Vector3 point, out Vector3 outward);
                var f = Sample(m.Gene.Along);
                Vector3 look = Mathf.Abs(Vector3.Dot(f.Forward, outward)) > 0.9f ? f.Up : f.Forward;
                m.Holder.SetPositionAndRotation(point, Quaternion.LookRotation(look, outward));
            }
        }

        void AnimateDetails(float dt)
        {
            _jawSnap.Update(0f, 200f, 14f, dt);
            float open = 14f + Mathf.Sin(Time.time * 1.7f) * 2f + Mathf.Clamp(_jawSnap.Value, -1f, 3f) * 16f;
            foreach (var (t, sign) in _jaws) t.localRotation = Quaternion.Euler(sign * open, 0f, 0f);

            _squash.Update(0f, 160f, 10f, dt);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f);
            foreach (var (p, c) in _glowers) p.Glow(c * (0.35f + 0.8f * pulse));

            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - dt * 7f);
                _bodyPaint.Flash(_flash * 0.8f);
            }
        }

        // ---- Reactions --------------------------------------------------------------------

        public void Snap() => _jawSnap.Velocity = 14f;

        public void Flash()
        {
            _flash = 1f;
            _squash.Velocity += 2.2f;
        }

        public void Punch(float amount) => _squash.Velocity += amount;

        // ---- Editor support ---------------------------------------------------------------

        /// <summary>Finds where a ray meets the body, in gene coordinates. Used by the 3D genome editor.</summary>
        public bool Pick(Ray ray, out float along, out float side, out float lift, out Vector3 point)
        {
            along = side = lift = 0f;
            point = Vector3.zero;
            float best = float.MaxValue;
            bool hit = false;
            for (int i = 0; i < Nodes; i++)
            {
                var f = _frames[i];
                Vector3 oc = f.Center - ray.origin;
                float tca = Vector3.Dot(oc, ray.direction);
                float d2 = oc.sqrMagnitude - tca * tca;
                float r2 = f.Radius * f.Radius;
                if (d2 > r2 || tca <= 0f) continue;
                float t = tca - Mathf.Sqrt(r2 - d2);
                if (t >= best) continue;
                best = t;
                hit = true;
                point = ray.GetPoint(t);
                along = i / (float)(Nodes - 1);
                Vector3 n = (point - f.Center).normalized;
                side = Vector3.Dot(n, f.Right) >= 0f ? 1f : -1f;
                lift = Mathf.Clamp01(Mathf.Asin(Mathf.Clamp(Vector3.Dot(n, f.Up), -1f, 1f)) / (Mathf.PI * 0.5f));
            }
            return hit;
        }

        void OnDestroy()
        {
            if (_bodyMesh != null) Destroy(_bodyMesh);
        }
    }
}
