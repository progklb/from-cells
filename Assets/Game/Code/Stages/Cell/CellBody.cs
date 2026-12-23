using System.Collections.Generic;
using Groundwork.Motion;
using UnityEngine;
using Core;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>
    /// The pool-stage expression of a genome. Reads the same gene coordinates the 3D body reads.
    /// Local +x faces forward; body radius is roughly 1 in local units.
    /// </summary>
    public sealed class CellBody : MonoBehaviour
    {
        /// <summary>A part that can touch other cells.</summary>
        public sealed class ContactPart
        {
            public PartKind Kind;
            /// <summary>Where the tip is now, following the body's bend.</summary>
            public Vector2 LocalTip;
            /// <summary>Where the tip is on the unbent body.</summary>
            public Vector2 RestTip;
            public float Cooldown;
        }

        /// <summary>Something that rides on the body and follows its bend: a part, the nucleus, a sensor.</summary>
        struct Rider
        {
            public Transform T;
            public Vector2 Rest;
            public float Z, Degrees;
        }

        const int MembraneSides = 18;

        readonly List<ContactPart> _contacts = new List<ContactPart>();
        readonly List<Paint> _waving = new List<Paint>();
        readonly List<Transform> _sensors = new List<Transform>();
        readonly List<(Transform t, float sign)> _jaws = new List<(Transform, float)>();
        readonly List<(Paint p, Color c)> _glowers = new List<(Paint, Color)>();

        readonly List<Rider> _riders = new List<Rider>();
        readonly CellSpine _spine = new CellSpine();
        Vector3[] _restVerts, _verts;
        bool _wasBent;

        /// <summary>Off in the editor, where parts are placed against the unbent shape.</summary>
        public bool Flexible = true;

        Genome _genome;
        Mesh _bodyMesh;
        Paint _bodyPaint;
        Jelly _jelly;
        Spring _snap;
        float _flash;
        bool _hostile;
        Transform _partsRoot;

        public Jelly Jelly => _jelly;
        public IReadOnlyList<ContactPart> Contacts => _contacts;

        public static CellBody Create(Transform parent, Genome genome, bool hostile)
        {
            var go = new GameObject("CellBody");
            go.transform.SetParent(parent, false);
            var body = go.AddComponent<CellBody>();
            body._jelly = go.AddComponent<Jelly>();
            body.Rebuild(genome, hostile);
            return body;
        }

        public void Rebuild(Genome genome, bool hostile)
        {
            _genome = genome;
            _hostile = hostile;
            if (_partsRoot != null) Destroy(_partsRoot.gameObject);
            if (_bodyMesh != null) Destroy(_bodyMesh);
            _contacts.Clear();
            _waving.Clear();
            _sensors.Clear();
            _jaws.Clear();
            _glowers.Clear();

            _partsRoot = new GameObject("Parts").transform;
            _partsRoot.SetParent(transform, false);

            BuildMembrane();
            foreach (var gene in genome.Parts)
            {
                BuildPart(gene, 1f);
                if (gene.Mirrored) BuildPart(gene, -1f);
            }
            PrepareBend();
        }

        /// <summary>Remembers the unbent shape, so each frame's bend starts from it.</summary>
        void PrepareBend()
        {
            _spine.Fit(Rx, _genome.Length);
            _restVerts = _bodyMesh.vertices;
            _verts = (Vector3[])_restVerts.Clone();
            // The mesh moves within its rest bounds plus the bend; give it room so it is never culled early.
            var b = _bodyMesh.bounds;
            b.Expand(new Vector3(Rx, Rx, 0f));
            _bodyMesh.bounds = b;
            _riders.Clear();
            foreach (Transform t in _partsRoot)
            {
                if (t.name == "Membrane") continue;
                var p = t.localPosition;
                _riders.Add(new Rider { T = t, Rest = p, Z = p.z, Degrees = t.localEulerAngles.z });
            }
            _wasBent = false;
        }

        // ---- Geometry ---------------------------------------------------------------------

        float Rx => Mathf.Pow(_genome.Length, 0.75f);
        float Ry => Mathf.Pow(_genome.Length, -0.25f);

        /// <summary>The point on the membrane for a gene coordinate. side +1/-1 picks the flank.</summary>
        public Vector2 RimPoint(float along, float side)
        {
            float a = along * Mathf.PI * side;
            float g = _genome.GirthAt(along);
            return new Vector2(Mathf.Cos(a) * Rx, Mathf.Sin(a) * Ry * g);
        }

        /// <summary>Converts a local-space point back into a gene coordinate, for the editor.</summary>
        public float AlongFromPoint(Vector2 local, out float side)
        {
            side = local.y >= 0f ? 1f : -1f;
            return Mathf.Atan2(Mathf.Abs(local.y) / Ry, local.x / Rx) / Mathf.PI;
        }

        void Placement(PartGene gene, float side, out Vector2 pos, out float degrees)
        {
            if (gene.Mirrored)
            {
                pos = RimPoint(gene.Along, side);
                Vector2 next = RimPoint(Mathf.Clamp01(gene.Along + 0.01f), side) - RimPoint(Mathf.Clamp01(gene.Along - 0.01f), side);
                Vector2 outward = new Vector2(next.y, -next.x) * side;
                degrees = Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg;
                return;
            }
            // Midline genes sit on the body's axis; only the very ends are on the rim.
            bool rear = gene.Along > 0.5f;
            pos = new Vector2(Mathf.Cos(gene.Along * Mathf.PI) * Rx, 0f);
            degrees = rear ? 180f : 0f;
        }

        // ---- Construction -----------------------------------------------------------------

        void BuildMembrane()
        {
            var outline = new Vector2[MembraneSides];
            for (int i = 0; i < MembraneSides; i++)
            {
                float n = i / (float)MembraneSides;
                float side = n <= 0.5f ? 1f : -1f;
                float along = n <= 0.5f ? n * 2f : (1f - n) * 2f;
                outline[i] = RimPoint(along, side);
            }
            _bodyMesh = new ShapeBatch()
                .Facets(outline, new Vector2(0.12f * Rx, 0.1f * Ry), 0.58f, 1f)
                .Stroke(outline, 0.03f, new Color(1f, 1f, 1f, 0.85f))
                .ToDriftingMesh("Membrane");
            var (_, paint) = Sculpt.Make("Membrane", _partsRoot, _bodyMesh, Materials.Cell, _genome.Primary);
            _bodyPaint = paint;

            // Nucleus: a darker cut stone that lights up on hostile cells.
            Color core = _hostile ? Palette.Rose : Color.Lerp(_genome.Secondary, Palette.Void, 0.15f);
            var (nucleus, nPaint) = Sculpt.Make("Nucleus", _partsRoot, Mesh2D.Gem(6), Materials.Cell, core);
            nucleus.At(new Vector3(-0.18f * Rx, 0f, -0.02f), Vector3.one * 0.3f);
            nPaint.Wobble(0.004f);
            if (_hostile) nPaint.Glow(Palette.Rose * 0.8f);

            var (organelle, oPaint) = Sculpt.Make("Organelle", _partsRoot, Mesh2D.Gem(5), Materials.Cell, Palette.Darken(_genome.Primary, 0.62f));
            organelle.At(new Vector3(-0.55f * Rx, -0.32f * Ry, -0.015f), Vector3.one * 0.12f);
            oPaint.Wobble(0f);

            Sensor(new Vector2(0.55f * Rx, 0.24f * Ry), 0.07f);
            Sensor(new Vector2(0.55f * Rx, -0.24f * Ry), 0.07f);
        }

        void Sensor(Vector2 pos, float size)
        {
            var (s, p) = Sculpt.Make("Sensor", _partsRoot, Mesh2D.Disc(), Materials.Cell, Palette.Void);
            s.At(new Vector3(pos.x, pos.y, -0.04f), Vector3.one * size);
            p.Wobble(0f);
            _sensors.Add(s.transform);
        }

        void BuildPart(PartGene gene, float side)
        {
            Placement(gene, side, out Vector2 pos, out float degrees);
            var root = new GameObject(gene.Kind.ToString()).transform;
            root.SetParent(_partsRoot, false);
            bool onTop = gene.Kind == PartKind.Toxin || gene.Kind == PartKind.Lure || gene.Kind == PartKind.Eyespot;
            root.localPosition = new Vector3(pos.x, pos.y, onTop ? -0.05f : 0.03f);
            root.localRotation = Quaternion.Euler(0f, 0f, degrees);
            root.localScale = Vector3.one * gene.Size;

            Color main = _genome.Primary;
            Color accent = _genome.Secondary;
            float tipReach = 0f;

            switch (gene.Kind)
            {
                case PartKind.Filter:
                    Piece(root, CellPartMeshes.FilterMouth(), accent);
                    break;
                case PartKind.Jaw:
                    _jaws.Add((Piece(root, CellPartMeshes.Mandible(), Color.Lerp(accent, Color.white, 0.25f)).t, 1f));
                    var lower = Piece(root, CellPartMeshes.Mandible(), Color.Lerp(accent, Color.white, 0.25f)).t;
                    lower.localScale = new Vector3(1f, -1f, 1f);
                    _jaws.Add((lower, -1f));
                    tipReach = 0.55f;
                    break;
                case PartKind.Flagellum:
                {
                    var (_, p) = Piece(root, CellPartMeshes.Taper("tail", 1.5f, 0.09f, 0.012f), main);
                    p.Wave(0.2f);
                    _waving.Add(p);
                    break;
                }
                case PartKind.Cilia:
                {
                    var (_, p) = Piece(root, CellPartMeshes.Hairs("cilia", 5, 0.42f, 0.4f), Color.Lerp(main, Color.white, 0.2f));
                    p.Wave(0.08f);
                    _waving.Add(p);
                    break;
                }
                case PartKind.Spike:
                    Piece(root, CellPartMeshes.Spike(), Color.Lerp(accent, Color.white, 0.35f));
                    tipReach = 0.65f;
                    break;
                case PartKind.Eyespot:
                {
                    var (lens, _) = Piece(root, Mesh2D.Gem(8), Palette.Void);
                    lens.localScale = Vector3.one * 0.2f;
                    var (glint, gp) = Piece(root, Mesh2D.Disc(), Palette.Accent);
                    glint.localPosition = new Vector3(0f, 0f, -0.01f);
                    glint.localScale = Vector3.one * 0.075f;
                    gp.Glow(Palette.Accent * 0.6f);
                    _sensors.Add(glint);
                    break;
                }
                case PartKind.Toxin:
                {
                    Color toxin = new Color(0.62f, 0.86f, 0.28f);
                    var (sac, sp) = Piece(root, Mesh2D.Gem(6), toxin);
                    sac.localScale = Vector3.one * 0.2f;
                    _glowers.Add((sp, toxin));
                    break;
                }
                case PartKind.Shell:
                    Piece(root, CellPartMeshes.Plate(), Color.Lerp(accent, Palette.Void, 0.3f));
                    break;
                case PartKind.Fuzz:
                {
                    var (_, p) = Piece(root, CellPartMeshes.Hairs("fuzz", 11, 0.5f, 0.24f), Color.Lerp(main, Palette.PaleStone, 0.6f));
                    p.Wave(0.02f);
                    break;
                }
                case PartKind.Jet:
                {
                    // A muscular bladder with a nozzle; it glows faintly while charged.
                    var (bladder, _) = Piece(root, Mesh2D.Gem(6), Color.Lerp(main, Palette.PaleStone, 0.35f));
                    bladder.localPosition = new Vector3(0.06f, 0f, 0f);
                    bladder.localScale = new Vector3(0.2f, 0.15f, 1f);
                    var (nozzle, np) = Piece(root, CellPartMeshes.Nozzle(), Color.Lerp(accent, Color.white, 0.2f));
                    nozzle.localPosition = new Vector3(0.18f, 0f, -0.01f);
                    _glowers.Add((np, Palette.Accent * 0.6f));
                    break;
                }
                case PartKind.Lure:
                {
                    Piece(root, CellPartMeshes.Taper("stalk", 0.5f, 0.022f, 0.012f), main);
                    var (bulb, bp) = Piece(root, Mesh2D.Gem(4), accent);
                    bulb.localPosition = new Vector3(0.56f, 0f, -0.02f);
                    bulb.localScale = Vector3.one * 0.12f;
                    _glowers.Add((bp, accent));
                    break;
                }
            }

            if (tipReach > 0f)
            {
                float rad = degrees * Mathf.Deg2Rad;
                Vector2 tip = pos + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * tipReach * gene.Size;
                _contacts.Add(new ContactPart { Kind = gene.Kind, LocalTip = tip, RestTip = tip });
            }
        }

        (Transform t, Paint p) Piece(Transform parent, Mesh mesh, Color tint)
        {
            var (go, paint) = Sculpt.Make("Piece", parent, mesh, Materials.Cell, tint);
            paint.Wobble(0.004f);
            return (go.transform, paint);
        }

        // ---- Animation --------------------------------------------------------------------

        public void Snap() => _snap.Velocity = 16f;

        public void Flash()
        {
            _flash = 1f;
            _jelly.Punch(0.3f);
        }

        /// <summary>Called every frame. speed01 drives tails and stretch; look is a world direction.</summary>
        public void Animate(float dt, float speed01, Vector2 lookWorld) => Animate(dt, speed01, lookWorld, transform.eulerAngles.z);

        /// <summary>
        /// As above, with the heading given in degrees anticlockwise, for a body that doesn't turn in its own plane:
        /// the tide lays the cell flat on the floor and turns it about the vertical.
        /// </summary>
        public void Animate(float dt, float speed01, Vector2 lookWorld, float heading)
        {
            foreach (var p in _waving) p.Wave(Mathf.Lerp(0.06f, 0.2f, speed01));
            _jelly.Lean(speed01 * 0.1f);

            _snap.Update(0f, 220f, 15f, dt);
            float open = 16f + Mathf.Sin(Time.time * 2f) * 3f - _snap.Value * 6f;
            foreach (var (t, sign) in _jaws) t.localRotation = Quaternion.Euler(0f, 0f, sign * open);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f);
            foreach (var (p, c) in _glowers) p.Glow(c * (0.25f + 0.6f * pulse));

            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - dt * 6f);
                _bodyPaint.Glow(new Color(1f, 0.9f, 0.88f) * _flash * 0.8f);
            }

            if (Flexible)
            {
                _spine.Tick(dt, heading, speed01);
                Bend();
            }
            if (SkeletonOverlay.On) DrawSkeleton();
        }

        /// <summary>
        /// The debug view of this body: the unbent midline (grey), the live spine with its joints (cyan),
        /// each part's anchor tied to the spine (green), and the tips that can wound (red).
        /// </summary>
        void DrawSkeleton()
        {
            const int Stations = 9;
            float joint = 0.06f * transform.lossyScale.x;
            Vector3 W(Vector2 local) => transform.TransformPoint(new Vector3(local.x, local.y, -0.3f));

            Vector3 restPrev = default, bentPrev = default;
            for (int i = 0; i < Stations; i++)
            {
                float x = Mathf.Lerp(Rx, -Rx, i / (float)(Stations - 1));
                Vector3 rest = W(new Vector2(x, 0f));
                Vector3 bent = W(Flexible ? _spine.Map(new Vector2(x, 0f)) : new Vector2(x, 0f));
                if (i > 0)
                {
                    SkeletonOverlay.Line(restPrev, rest, SkeletonOverlay.Rest);
                    SkeletonOverlay.Line(bentPrev, bent, SkeletonOverlay.Bone);
                }
                SkeletonOverlay.Joint2D(bent, i == 0 ? joint * 1.6f : joint, SkeletonOverlay.Bone);
                restPrev = rest;
                bentPrev = bent;
            }

            foreach (var rider in _riders)
            {
                if (rider.T == null) continue;
                Vector2 onSpine = new Vector2(Mathf.Clamp(rider.Rest.x, -Rx, Rx), 0f);
                Vector3 from = W(Flexible ? _spine.Map(onSpine) : onSpine);
                Vector3 at = W(rider.T.localPosition);
                SkeletonOverlay.Line(from, at, SkeletonOverlay.Anchor);
                SkeletonOverlay.Joint2D(at, joint * 0.7f, SkeletonOverlay.Anchor);
            }
            foreach (var c in _contacts) SkeletonOverlay.Joint2D(W(c.LocalTip), joint * 1.2f, SkeletonOverlay.Tip);
        }

        /// <summary>
        /// A shove from outside (another cell, a rock). worldPoint is where it landed, worldVelocity how
        /// hard and which way, in world units per second. The body gives there and springs back.
        /// </summary>
        public void Knock(Vector2 worldPoint, Vector2 worldVelocity)
        {
            if (!Flexible) return;
            Vector2 local = transform.InverseTransformPoint(worldPoint);
            Vector2 push = transform.InverseTransformVector(worldVelocity);
            _spine.Knock(local, push, Time.deltaTime);
        }

        /// <summary>Lays the membrane, parts and contact tips along the spine's current bend.</summary>
        void Bend()
        {
            bool bent = _spine.Bent;
            // Once straight, leave everything at rest until the next bend.
            if (!bent && !_wasBent) return;
            _wasBent = bent;

            for (int i = 0; i < _restVerts.Length; i++)
            {
                var r = _restVerts[i];
                Vector2 m = _spine.Map(r);
                _verts[i] = new Vector3(m.x, m.y, r.z);
            }
            _bodyMesh.vertices = _verts;

            foreach (var rider in _riders)
            {
                if (rider.T == null) continue;
                Vector2 m = _spine.Map(rider.Rest, out float turn);
                rider.T.localPosition = new Vector3(m.x, m.y, rider.Z);
                rider.T.localRotation = Quaternion.Euler(0f, 0f, rider.Degrees + turn);
            }
            foreach (var c in _contacts) c.LocalTip = _spine.Map(c.RestTip);
        }

        void OnDestroy()
        {
            if (_bodyMesh != null) Destroy(_bodyMesh);
        }
    }
}
