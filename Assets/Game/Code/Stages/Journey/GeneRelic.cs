using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// A gene lying in the water, waiting to be taken: the only way the tide teaches a new part. A husk is the
    /// pale, empty membrane of an older line, found by exploring; a seed is what a killed creature leaves
    /// behind, and dissolves if left too long. Both hold a slowly turning amber seed, with a faint column of
    /// light above it so it can be seen from a distance.
    /// </summary>
    public sealed class GeneRelic : MonoBehaviour
    {
        Transform _seed, _ring;
        float _size, _spin, _life;

        public PartKind Kind { get; private set; }
        public bool IsHusk { get; private set; }
        /// <summary>The body length the relic was made for: it is sized and found at that scale.</summary>
        public float Size => _size;
        /// <summary>Seconds left before a seed dissolves. Husks keep.</summary>
        public float Life => _life;

        public static GeneRelic Create(Transform parent, PartKind kind, bool husk, Vector3 at, float size, float life)
        {
            var go = new GameObject(husk ? "Husk" : "GeneSeed");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var r = go.AddComponent<GeneRelic>();
            r.Kind = kind;
            r.IsHusk = husk;
            r._size = size;
            r._life = life;
            r.Build();
            go.AddComponent<PopIn>();
            return r;
        }

        void Build()
        {
            float s = _size;
            if (IsHusk)
            {
                // The membrane of a line long gone, in pale stone, wearing the part it knew how to build.
                var shell = new Genome
                {
                    Primary = Color.Lerp(Palette.PaleStone, Palette.Stone, 0.3f),
                    Secondary = Palette.Amber,
                    Parts = { new PartGene(PartKind.Filter, 0f), new PartGene(Kind, PartCatalog.Info(Kind).Paired ? 0.4f : 0.6f, 1f) },
                };
                var husk = TideCell.Create(transform, shell);
                husk.transform.localScale = Vector3.one * s * 1.1f;
                husk.transform.localPosition = Vector3.up * s * 0.05f;
                husk.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }

            var seed = new GameObject("Seed").transform;
            seed.SetParent(transform, false);
            seed.localPosition = Vector3.up * s * (IsHusk ? 0.25f : 0.35f);
            for (int i = 0; i < 2; i++)
            {
                // Two cones base to base: a long, cut gem.
                var (cone, paint) = Sculpt.Make("Half", seed, Mesh3D.Cone(), Materials.Creature, Palette.Amber);
                paint.Glow(Palette.Amber * 0.9f);
                cone.transform.localScale = new Vector3(0.22f, 0.28f, 0.22f) * s;
                cone.transform.localRotation = Quaternion.Euler(i == 0 ? 0f : 180f, 0f, 0f);
            }
            _seed = seed;

            var (ring, _) = Sculpt.Make("Ring", transform, TideMeshes.Ring(), Materials.Glow, new Color(Palette.Amber.r, Palette.Amber.g, Palette.Amber.b, 0.45f));
            ring.transform.localPosition = Vector3.up * s * 0.02f;
            ring.transform.localScale = Vector3.one * s * 0.45f;
            _ring = ring.transform;
            var (shaft, _) = Sculpt.Make("Shaft", transform, TideMeshes.Shaft(), Materials.Glow, new Color(Palette.Amber.r, Palette.Amber.g, Palette.Amber.b, 0.12f));
            shaft.transform.localScale = new Vector3(s * 0.12f, s * 4f, s * 0.12f);
        }

        /// <summary>Turns, bobs and ages the relic. Returns false once a seed has dissolved.</summary>
        public bool Tick(float dt)
        {
            _spin += dt;
            _seed.localRotation = Quaternion.Euler(0f, _spin * 70f, 0f);
            _seed.localPosition = Vector3.up * _size * ((IsHusk ? 0.25f : 0.35f) + Mathf.Sin(_spin * 2f) * 0.05f);
            _ring.localScale = Vector3.one * _size * (0.45f + Mathf.Sin(_spin * 3f) * 0.04f);
            if (IsHusk) return true;
            _life -= dt;
            // A seed about to dissolve flickers.
            if (_life < 5f) _seed.gameObject.SetActive(Mathf.Repeat(_life * 4f, 1f) > 0.3f);
            return _life > 0f;
        }
    }
}
