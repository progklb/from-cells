using System;
using System.Collections.Generic;

namespace LongMemory
{
    /// <summary>
    /// Rules of the genome editor, independent of how it's displayed. Both the pool's
    /// 2D editor and the land's 3D editor go through this one class; only the pricing,
    /// the gene capacity and the set of known parts differ.
    /// Edits are free to try: the editor keeps a running <see cref="Bill"/> of what changed since
    /// it opened, and only <see cref="Commit"/> pays it. Taking a change back takes it off the bill.
    /// </summary>
    public sealed class EvolutionLab
    {
        public static float MinLength => GeneCatalog.Instance.MinLength;
        public static float MaxLength => GeneCatalog.Instance.MaxLength;
        public static float MinGirth => GeneCatalog.Instance.MinGirth;
        public static float MaxGirth => GeneCatalog.Instance.MaxGirth;
        public static float LengthStep => GeneCatalog.Instance.LengthStep;
        public static float GirthStep => GeneCatalog.Instance.GirthStep;

        readonly GameSession _session;
        readonly Func<PartKind, bool> _knows;
        /// <summary>The body as it was when the editor opened (or was last committed).</summary>
        Genome _before;
        /// <summary>Net thickening steps since then; thinning counts down.</summary>
        int _girthSteps;

        public EvolutionLab(GameSession session, IGenePricing pricing = null, int capacity = Genome.MaxParts, Func<PartKind, bool> knows = null)
        {
            _session = session;
            Pricing = pricing ?? new BiomassPricing(session);
            Capacity = Math.Min(capacity, Genome.MaxParts);
            _knows = knows ?? (_ => true);
            _before = Genome.Clone();
        }

        public Genome Genome => _session.Player;
        public int Biomass => _session.Biomass;
        public IGenePricing Pricing { get; }
        /// <summary>How many genes this body has room for. In the pool it grows with size.</summary>
        public int Capacity { get; private set; }

        /// <summary>Gives the body room for a different number of genes, as when it grows mid-edit.</summary>
        public void Resize(int capacity)
        {
            Capacity = Math.Min(Math.Max(0, capacity), Genome.MaxParts);
            Changed?.Invoke();
        }

        /// <summary>Tells the views that something outside the lab changed what it shows, such as the nutrients held.</summary>
        public void Touch() => Changed?.Invoke();

        /// <summary>Raised after any change to the genome so that views can rebuild.</summary>
        public event Action Changed;

        /// <summary>Everything changed since the editor opened, priced but not yet paid.</summary>
        public GeneBill Bill => BillFor(Genome, _girthSteps);
        public bool HasChanges => !Bill.IsEmpty;

        /// <summary>
        /// Whether the body differs in any way from when the editor opened or was last committed, free changes
        /// such as pigment included. Leaving with an edited body asks whether to keep it.
        /// </summary>
        public bool IsEdited
        {
            get
            {
                if (HasChanges || _girthSteps != 0 || Genome.Primary != _before.Primary || Genome.Secondary != _before.Secondary) return true;
                if (!UnityEngine.Mathf.Approximately(Genome.Length, _before.Length) || Genome.Parts.Count != _before.Parts.Count) return true;
                for (int i = 0; i < Genome.Parts.Count; i++)
                    if (!Genome.Parts[i].Equals(_before.Parts[i])) return true;
                for (int i = 0; i < Genome.Girth.Length; i++)
                    if (i >= _before.Girth.Length || !UnityEngine.Mathf.Approximately(Genome.Girth[i], _before.Girth[i])) return true;
                return false;
            }
        }

        public bool IsKnown(PartKind kind) => _knows(kind);
        public bool IsFull => Genome.Parts.Count >= Capacity;

        /// <summary>True if adding one of these would keep the whole bill payable.</summary>
        public bool CanAfford(PartKind kind)
        {
            var trial = Genome.Clone();
            trial.Parts.Add(new PartGene(kind, 0.5f));
            return Pricing.CanPay(BillFor(trial, _girthSteps));
        }

        public bool TryAdd(PartGene gene)
        {
            if (IsFull || !IsKnown(gene.Kind) || !CanAfford(gene.Kind)) return false;
            Genome.Parts.Add(gene);
            Changed?.Invoke();
            return true;
        }

        /// <summary>A part added in this session comes off the bill; one the body already had refunds half on commit.</summary>
        public void RemoveAt(int index)
        {
            if (index < 0 || index >= Genome.Parts.Count) return;
            Genome.Parts.RemoveAt(index);
            Changed?.Invoke();
        }

        public bool Stretch(float delta)
        {
            float next = UnityEngine.Mathf.Clamp(Genome.Length + delta, MinLength, MaxLength);
            if (UnityEngine.Mathf.Approximately(next, Genome.Length)) return false;
            var trial = Genome.Clone();
            trial.Length = next;
            if (!Pricing.CanPay(BillFor(trial, _girthSteps))) return false;
            Genome.Length = next;
            Changed?.Invoke();
            return true;
        }

        public bool Fatten(float delta)
        {
            int steps = _girthSteps + Math.Sign(delta);
            if (!Pricing.CanPay(BillFor(Genome, steps))) return false;
            bool moved = false;
            for (int i = 0; i < Genome.Girth.Length; i++)
            {
                float g = Clamped(Genome.Girth[i] + delta);
                moved |= !UnityEngine.Mathf.Approximately(g, Genome.Girth[i]);
                Genome.Girth[i] = g;
            }
            if (!moved) return false;
            _girthSteps = steps;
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

        /// <summary>Pays the bill and makes the current body the new starting point.</summary>
        public void Commit()
        {
            Pricing.Pay(Bill);
            _before = Genome.Clone();
            _girthSteps = 0;
            Changed?.Invoke();
        }

        /// <summary>Puts the body back as it was when the editor opened. Nothing is charged.</summary>
        public void Revert()
        {
            Genome.Length = _before.Length;
            Genome.Girth = (float[])_before.Girth.Clone();
            Genome.Parts = new List<PartGene>(_before.Parts);
            Genome.Primary = _before.Primary;
            Genome.Secondary = _before.Secondary;
            _girthSteps = 0;
            Changed?.Invoke();
        }

        GeneBill BillFor(Genome now, int girthSteps)
        {
            int lengthSteps = UnityEngine.Mathf.RoundToInt(UnityEngine.Mathf.Abs(now.Length - _before.Length) / LengthStep);
            return GeneBill.Between(_before, now, lengthSteps + Math.Abs(girthSteps));
        }

        static float Clamped(float g) => UnityEngine.Mathf.Clamp(g, MinGirth, MaxGirth);
    }
}
