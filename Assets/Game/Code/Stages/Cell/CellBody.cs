using System.Collections.Generic;
using UnityEngine;

namespace Gloop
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
            public Vector2 LocalTip;
            public float Cooldown;
        }

        readonly List<ContactPart> _contacts = new List<ContactPart>();
        readonly List<Paint> _waving = new List<Paint>();
        readonly List<Transform> _pupils = new List<Transform>();
        readonly List<Transform> _eyes = new List<Transform>();
        readonly List<(Transform t, float sign)> _jaws = new List<(Transform, float)>();
        readonly List<(Transform t, Paint p)> _glowers = new List<(Transform, Paint)>();

        Genome _genome;
        Mesh _bodyMesh;
        Paint _bodyPaint;
        Jelly _jelly;
        Spring _snap;
        float _flash, _blink;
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
            body._blink = Random.Range(1f, 4f);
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
            _pupils.Clear();
            _eyes.Clear();
            _jaws.Clear();
            _glowers.Clear();

            _partsRoot = new GameObject("Parts").transform;
            _partsRoot.SetParent(transform, false);

            BuildMembrane();
            BuildFace();
            foreach (var gene in genome.Parts)
            {
                BuildPart(gene, 1f);
                if (gene.Mirrored) BuildPart(gene, -1f);
            }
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
            float x = Mathf.Cos(gene.Along * Mathf.PI) * Rx;
            pos = new Vector2(x, 0f);
            degrees = rear ? 180f : 0f;
        }

        // ---- Construction -----------------------------------------------------------------

        void BuildMembrane()
        {
            const int segments = 44;
            var outline = new Vector2[segments];
            for (int i = 0; i < segments; i++)
            {
                float n = i / (float)segments;
                float side = n <= 0.5f ? 1f : -1f;
                float along = n <= 0.5f ? n * 2f : (1f - n) * 2f;
                outline[i] = RimPoint(along, side);
            }
            _bodyMesh = new Mesh2D()
                .Fan(outline, Vector2.zero, new Color(1f, 1f, 1f, 0.82f), new Color(0.74f, 0.74f, 0.8f, 0.96f), 0.1f)
                .Stroke(outline, Vector2.zero, 0.075f, Mesh2D.OutlineShade)
                .Build("Membrane");
            var (go, paint) = Sculpt.Make("Membrane", _partsRoot, _bodyMesh, Materials.Blob, _genome.Primary);
            _bodyPaint = paint.Wobble(0.035f);

            var (nucleus, nPaint) = Sculpt.Make("Nucleus", _partsRoot, Mesh2D.SoftCircle(), Materials.Blob, _genome.Secondary);
            nPaint.Wobble(0.02f);
            nucleus.At(new Vector3(-0.2f * Rx, 0.02f, -0.02f), Vector3.one * 0.34f);

            var (spot, sPaint) = Sculpt.Make("Vacuole", _partsRoot, Mesh2D.SoftCircle(), Materials.Blob, new Color(1f, 1f, 1f, 0.3f));
            spot.At(new Vector3(-0.5f * Rx, -0.32f * Ry, -0.015f), Vector3.one * 0.13f);
            sPaint.Wobble(0.01f);
            var (shine, shPaint) = Sculpt.Make("Shine", _partsRoot, Mesh2D.FlatCircle(), Materials.Blob, new Color(1f, 1f, 1f, 0.35f));
            shine.At(new Vector3(0.2f * Rx, 0.55f * Ry, -0.03f), new Vector3(0.28f, 0.12f, 1f));
            shPaint.Wobble(0f);
        }

        void BuildFace()
        {
            float x = 0.48f * Rx;
            float y = 0.3f * Ry;
            Eye(new Vector2(x, y), 0.2f);
            Eye(new Vector2(x, -y), 0.2f);
            if (_hostile)
            {
                Brow(new Vector2(x + 0.03f, y + 0.16f), -28f);
                Brow(new Vector2(x + 0.03f, -y - 0.16f), 28f);
            }
        }

        void Eye(Vector2 pos, float size)
        {
            var (white, _) = Sculpt.Make("Eye", _partsRoot, Mesh2D.SoftCircle(), Materials.Blob, Color.white);
            white.At(new Vector3(pos.x, pos.y, -0.04f), Vector3.one * size);
            var (pupil, pPaint) = Sculpt.Make("Pupil", white.transform, Mesh2D.FlatCircle(), Materials.Blob, Palette.Ink);
            pPaint.Wobble(0f);
            pupil.At(new Vector3(0f, 0f, -0.01f), Vector3.one * 0.55f);
            _eyes.Add(white.transform);
            _pupils.Add(pupil.transform);
        }

        void Brow(Vector2 pos, float degrees)
        {
            var (b, p) = Sculpt.Make("Brow", _partsRoot, Mesh2D.FlatCircle(), Materials.Blob, Palette.Ink);
            p.Wobble(0f);
            b.At(new Vector3(pos.x, pos.y, -0.06f), new Vector3(0.05f, 0.2f, 1f));
            b.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        void BuildPart(PartGene gene, float side)
        {
            Placement(gene, side, out Vector2 pos, out float degrees);
            var root = new GameObject(gene.Kind.ToString()).transform;
            root.SetParent(_partsRoot, false);
            bool behind = gene.Kind != PartKind.Toxin && gene.Kind != PartKind.Lure && gene.Kind != PartKind.Eyespot;
            root.localPosition = new Vector3(pos.x, pos.y, behind ? 0.03f : -0.05f);
            root.localRotation = Quaternion.Euler(0f, 0f, degrees);
            root.localScale = Vector3.one * gene.Size;

            Color main = _genome.Primary;
            Color accent = _genome.Secondary;
            float tipReach = 0f;

            switch (gene.Kind)
            {
                case PartKind.Filter:
                    Piece(root, CellPartMeshes.SieveMouth(), accent);
                    break;
                case PartKind.Jaw:
                    _jaws.Add((Piece(root, CellPartMeshes.Mandible(), accent).t, 1f));
                    var lower = Piece(root, CellPartMeshes.Mandible(), accent).t;
                    lower.localScale = new Vector3(1f, -1f, 1f);
                    _jaws.Add((lower, -1f));
                    tipReach = 0.55f;
                    break;
                case PartKind.Flagellum:
                {
                    var (t, p) = Piece(root, CellPartMeshes.Taper("tail", 1.5f, 0.11f, 0.025f), main);
                    p.Wave(0.2f);
                    _waving.Add(p);
                    break;
                }
                case PartKind.Cilia:
                {
                    var (t, p) = Piece(root, CellPartMeshes.Hairs("cilia", 5, 0.42f, 0.42f), Palette.Darken(main, 0.9f));
                    p.Wave(0.08f);
                    _waving.Add(p);
                    break;
                }
                case PartKind.Spike:
                    Piece(root, CellPartMeshes.Spike(), Color.Lerp(accent, Color.white, 0.4f));
                    tipReach = 0.65f;
                    break;
                case PartKind.Eyespot:
                {
                    Eye(pos + (pos.normalized * 0.05f), 0.26f * gene.Size);
                    break;
                }
                case PartKind.Toxin:
                {
                    var (halo, hp) = Piece(root, Mesh2D.GlowCircle(), new Color(0.6f, 1f, 0.2f, 0.5f));
                    halo.localScale = Vector3.one * 0.5f;
                    var (sac, sp) = Piece(root, Mesh2D.SoftCircle(), new Color(0.65f, 0.95f, 0.25f));
                    sac.localScale = Vector3.one * 0.25f;
                    _glowers.Add((sac, sp));
                    break;
                }
                case PartKind.Shell:
                    Piece(root, CellPartMeshes.ShellPlate(), Color.Lerp(accent, Palette.Ink, 0.25f));
                    break;
                case PartKind.Fuzz:
                {
                    var (t, p) = Piece(root, CellPartMeshes.Hairs("fuzz", 9, 0.5f, 0.28f), Color.Lerp(main, Color.white, 0.55f));
                    p.Wave(0.03f);
                    break;
                }
                case PartKind.Lure:
                {
                    var (stalk, sp) = Piece(root, CellPartMeshes.Taper("stalk", 0.55f, 0.035f, 0.02f), main);
                    var (halo, hp) = Piece(root, Mesh2D.GlowCircle(), new Color(accent.r, accent.g, accent.b, 0.5f));
                    halo.localPosition = new Vector3(0.6f, 0f, -0.01f);
                    halo.localScale = Vector3.one * 0.42f;
                    var (bulb, bp) = Piece(root, Mesh2D.SoftCircle(), accent);
                    bulb.localPosition = new Vector3(0.6f, 0f, -0.02f);
                    bulb.localScale = Vector3.one * 0.15f;
                    _glowers.Add((bulb, bp));
                    break;
                }
            }

            if (tipReach > 0f)
            {
                float rad = degrees * Mathf.Deg2Rad;
                Vector2 tip = pos + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * tipReach * gene.Size;
                _contacts.Add(new ContactPart { Kind = gene.Kind, LocalTip = tip });
            }
        }

        (Transform t, Paint p) Piece(Transform parent, Mesh mesh, Color tint)
        {
            var (go, paint) = Sculpt.Make("Piece", parent, mesh, Materials.Blob, tint);
            paint.Wobble(0.01f);
            return (go.transform, paint);
        }

        // ---- Animation --------------------------------------------------------------------

        public void Snap() => _snap.Velocity = 16f;

        public void Flash()
        {
            _flash = 1f;
            _jelly.Punch(0.5f);
        }

        /// <summary>Called every frame. speed01 drives tails and stretch; look is a world direction.</summary>
        public void Animate(float dt, float speed01, Vector2 lookWorld)
        {
            foreach (var p in _waving) p.Wave(Mathf.Lerp(0.08f, 0.26f, speed01));
            _jelly.Lean(speed01 * 0.16f);

            // Eyes track in world space, whichever way the body is pointing.
            Vector2 lookLocal = transform.InverseTransformDirection(lookWorld);
            foreach (var pupil in _pupils)
                pupil.localPosition = new Vector3(lookLocal.x * 0.35f, lookLocal.y * 0.35f, -0.01f);

            _blink -= dt;
            float lid = _blink < 0f ? 0.1f : 1f;
            if (_blink < -0.1f) _blink = Random.Range(1.5f, 5f);
            foreach (var e in _eyes)
            {
                var s = e.localScale;
                float wide = Mathf.Max(s.x, 0.01f);
                e.localScale = new Vector3(wide, wide * lid, wide);
            }

            _snap.Update(0f, 220f, 15f, dt);
            float open = 18f + Mathf.Sin(Time.time * 2.5f) * 4f - _snap.Value * 6f;
            foreach (var (t, sign) in _jaws) t.localRotation = Quaternion.Euler(0f, 0f, sign * open);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.5f);
            foreach (var (t, p) in _glowers) p.Glow(new Color(0.5f, 0.5f, 0.4f) * pulse);

            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - dt * 5f);
                _bodyPaint.Glow(new Color(1f, 0.85f, 0.85f) * _flash);
            }
        }

        void OnDestroy()
        {
            if (_bodyMesh != null) Destroy(_bodyMesh);
        }
    }
}
