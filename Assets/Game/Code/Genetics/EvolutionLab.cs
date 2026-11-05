using System;

namespace LongMemory
{
    /// <summary>
    /// Rules of the genome editor, independent of how it's displayed. Both the pool's
    /// 2D editor and the land's 3D editor spend biomass through this one class.
    /// </summary>
    public sealed class EvolutionLab
    {
        public const float MinLength = 0.9f, MaxLength = 2.2f;
        public const float MinGirth = 0.35f, MaxGirth = 1.6f;
        public const int ReshapeCost = 2;

        readonly GameSession _session;

        public EvolutionLab(GameSession session) => _session = session;

        public Genome Genome => _session.Player;
        public int Biomass => _session.Biomass;

        /// <summary>Raised after any change to the genome so that views can rebuild.</summary>
        public event Action Changed;

        public bool CanAfford(PartKind kind) => Biomass >= PartCatalog.Info(kind).Cost;
        public bool IsFull => Genome.Parts.Count >= Genome.MaxParts;

        public bool TryAdd(PartGene gene)
        {
            if (IsFull || !CanAfford(gene.Kind)) return false;
            _session.Biomass -= PartCatalog.Info(gene.Kind).Cost;
            Genome.Parts.Add(gene);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Removing refunds half, so experimenting is cheap but not free.</summary>
        public void RemoveAt(int index)
        {
            if (index < 0 || index >= Genome.Parts.Count) return;
            _session.Biomass += PartCatalog.Info(Genome.Parts[index].Kind).Cost / 2;
            Genome.Parts.RemoveAt(index);
            Changed?.Invoke();
        }

        public bool Stretch(float delta)
        {
            float next = UnityEngine.Mathf.Clamp(Genome.Length + delta, MinLength, MaxLength);
            if (UnityEngine.Mathf.Approximately(next, Genome.Length) || Biomass < ReshapeCost) return false;
            _session.Biomass -= ReshapeCost;
            Genome.Length = next;
            Changed?.Invoke();
            return true;
        }

        public bool Fatten(float delta)
        {
            if (Biomass < ReshapeCost) return false;
            _session.Biomass -= ReshapeCost;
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
