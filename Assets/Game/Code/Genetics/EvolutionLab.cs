using System;

namespace LongMemory
{
    /// <summary>
    /// Rules of the genome editor, independent of how it's displayed. Both the pool's
    /// 2D editor and the land's 3D editor go through this one class; only the pricing,
    /// the gene capacity and the set of known parts differ.
    /// </summary>
    public sealed class EvolutionLab
    {
        public const float MinLength = 0.9f, MaxLength = 2.2f;
        public const float MinGirth = 0.35f, MaxGirth = 1.6f;
        public const int ReshapeCost = BiomassPricing.ReshapeCost;

        readonly GameSession _session;
        readonly Func<PartKind, bool> _knows;

        public EvolutionLab(GameSession session, IGenePricing pricing = null, int capacity = Genome.MaxParts, Func<PartKind, bool> knows = null)
        {
            _session = session;
            Pricing = pricing ?? new BiomassPricing(session);
            Capacity = Math.Min(capacity, Genome.MaxParts);
            _knows = knows ?? (_ => true);
        }

        public Genome Genome => _session.Player;
        public int Biomass => _session.Biomass;
        public IGenePricing Pricing { get; }
        /// <summary>How many genes this body has room for. In the pool it grows with size.</summary>
        public int Capacity { get; }

        /// <summary>Raised after any change to the genome so that views can rebuild.</summary>
        public event Action Changed;

        public bool IsKnown(PartKind kind) => _knows(kind);
        public bool CanAfford(PartKind kind) => Pricing.CanAfford(kind);
        public bool IsFull => Genome.Parts.Count >= Capacity;

        public bool TryAdd(PartGene gene)
        {
            if (IsFull || !IsKnown(gene.Kind) || !CanAfford(gene.Kind)) return false;
            Pricing.Charge(gene.Kind);
            Genome.Parts.Add(gene);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Removing refunds half, so experimenting is cheap but not free.</summary>
        public void RemoveAt(int index)
        {
            if (index < 0 || index >= Genome.Parts.Count) return;
            Pricing.Refund(Genome.Parts[index].Kind);
            Genome.Parts.RemoveAt(index);
            Changed?.Invoke();
        }

        public bool Stretch(float delta)
        {
            float next = UnityEngine.Mathf.Clamp(Genome.Length + delta, MinLength, MaxLength);
            if (UnityEngine.Mathf.Approximately(next, Genome.Length) || !Pricing.CanAffordReshape) return false;
            Pricing.ChargeReshape();
            Genome.Length = next;
            Changed?.Invoke();
            return true;
        }

        public bool Fatten(float delta)
        {
            if (!Pricing.CanAffordReshape) return false;
            Pricing.ChargeReshape();
            for (int i = 0; i < Genome.Girth.Length; i++) Genome.Girth[i] = Clamped(Genome.Girth[i] + delta);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Sculpt the body around one point. Free, because the player should play with this.</summary>
        public void FattenAt(float along, float delta)
        {
            float x = along * (Genome.Girth.Length - 1);
            for (int i = 0; i < Genome.Girth.Length; i++)
            {
                float influence = UnityEngine.Mathf.Clamp01(1f - UnityEngine.Mathf.Abs(i - x));
                Genome.Girth[i] = Clamped(Genome.Girth[i] + delta * influence);
            }
            Changed?.Invoke();
        }

        public void Paint(UnityEngine.Color primary, UnityEngine.Color secondary)
        {
            Genome.Primary = primary;
            Genome.Secondary = secondary;
            Changed?.Invoke();
        }

        static float Clamped(float g) => UnityEngine.Mathf.Clamp(g, MinGirth, MaxGirth);
    }
}
