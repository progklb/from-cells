using System;
using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>One gene: where on the body a part sits. Stage views interpret these coordinates.</summary>
    [Serializable]
    public struct PartGene
    {
        public PartKind Kind;
        /// <summary>0 = nose, 1 = tail.</summary>
        public float Along;
        /// <summary>0 = on the flank, 1 = on the spine / dorsal midline.</summary>
        public float Lift;
        public float Size;
        public bool Mirrored;

        public PartGene(PartKind kind, float along, float lift = 0f, float size = 1f, bool? mirrored = null)
        {
            Kind = kind;
            Along = Mathf.Clamp01(along);
            Lift = Mathf.Clamp01(lift);
            Size = size;
            Mirrored = mirrored ?? PartCatalog.Info(kind).Paired;
        }

        public int Copies => Mirrored ? 2 : 1;
    }

    /// <summary>
    /// The heart of the game: the one data structure that travels from pool to tribe.
    /// Contains only *what the organism is*, never how it is drawn.
    /// </summary>
    [Serializable]
    public sealed class Genome
    {
        public const int MaxParts = 14;
        public const int GirthNodes = 5;

        public string Name = "Unnamed";
        public Color Primary = new Color(0.45f, 0.85f, 0.55f);
        public Color Secondary = new Color(1f, 0.85f, 0.35f);
        /// <summary>Body length multiplier. 1 = round cell, 2 = noodle.</summary>
        public float Length = 1.1f;
        /// <summary>Normalised body radius from nose to tail.</summary>
        public float[] Girth = { 0.75f, 1f, 1f, 0.9f, 0.6f };
        public List<PartGene> Parts = new List<PartGene>();

        public float GirthAt(float along)
        {
            float x = Mathf.Clamp01(along) * (Girth.Length - 1);
            int i = Mathf.Min((int)x, Girth.Length - 2);
            return Mathf.Lerp(Girth[i], Girth[i + 1], Mathf.SmoothStep(0f, 1f, x - i));
        }

        public bool Has(PartKind kind) => Count(kind) > 0;

        public int Count(PartKind kind)
        {
            int n = 0;
            foreach (var p in Parts) if (p.Kind == kind) n += p.Copies;
            return n;
        }

        public Traits ComputeTraits()
        {
            var t = new Traits { Speed = 1f, Sight = 1f };
            foreach (var p in Parts)
                t += PartCatalog.Info(p.Kind).Mods.Scaled(p.Size * p.Copies);
            t.Armor = Mathf.Min(t.Armor, 0.7f);
            t.Speed = Mathf.Max(t.Speed, 0.5f);
            return t;
        }

        public Genome Clone()
        {
            var g = (Genome)MemberwiseClone();
            g.Girth = (float[])Girth.Clone();
            g.Parts = new List<PartGene>(Parts);
            return g;
        }
    }
}
