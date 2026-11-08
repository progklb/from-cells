using System.Collections.Generic;

namespace LongMemory
{
    /// <summary>
    /// What an editing session has changed so far, in priced terms: parts added, parts taken off the
    /// starting body, and steps of reshaping. Nothing is paid until the genome is committed, so the
    /// player can try things and take them back for free.
    /// </summary>
    public readonly struct GeneBill
    {
        public static readonly GeneBill Empty = new GeneBill(new PartKind[0], new PartKind[0], 0);

        /// <summary>Parts the body didn't have when the editor opened. Each costs its full price.</summary>
        public readonly IReadOnlyList<PartKind> Added;
        /// <summary>Parts the body had when the editor opened. Each refunds half its price.</summary>
        public readonly IReadOnlyList<PartKind> Removed;
        public readonly int ReshapeSteps;

        public GeneBill(IReadOnlyList<PartKind> added, IReadOnlyList<PartKind> removed, int reshapeSteps)
        {
            Added = added;
            Removed = removed;
            ReshapeSteps = reshapeSteps;
        }

        public bool IsEmpty => Added.Count == 0 && Removed.Count == 0 && ReshapeSteps == 0;

        public GeneBill With(PartKind added)
        {
            var list = new List<PartKind>(Added) { added };
            return new GeneBill(list, Removed, ReshapeSteps);
        }

        public GeneBill WithReshape(int steps) => new GeneBill(Added, Removed, ReshapeSteps + steps);

        /// <summary>The difference between the body the editor opened with and the one it has now.</summary>
        public static GeneBill Between(Genome before, Genome now, int reshapeSteps)
        {
            var counts = new Dictionary<PartKind, int>();
            foreach (var p in now.Parts) counts[p.Kind] = (counts.TryGetValue(p.Kind, out int c) ? c : 0) + 1;
            foreach (var p in before.Parts) counts[p.Kind] = (counts.TryGetValue(p.Kind, out int c) ? c : 0) - 1;
            var added = new List<PartKind>();
            var removed = new List<PartKind>();
            foreach (var kv in counts)
            {
                for (int i = 0; i < kv.Value; i++) added.Add(kv.Key);
                for (int i = 0; i < -kv.Value; i++) removed.Add(kv.Key);
            }
            return new GeneBill(added, removed, reshapeSteps);
        }
    }

    /// <summary>How the genome editor charges for changes. The pool and the land pay in different currencies.</summary>
    public interface IGenePricing
    {
        string WalletLabel { get; }
        /// <summary>Rich text describing what the player holds once the pending bill is paid.</summary>
        string WalletText(GeneBill pending);
        /// <summary>True if the player could pay this bill (refunds count towards it).</summary>
        bool CanPay(GeneBill bill);
        void Pay(GeneBill bill);
        /// <summary>Rich text for the net cost of a bill, or "free" / a refund.</summary>
        string BillText(GeneBill bill);
        /// <summary>Rich text price, coloured red where the player falls short after the pending bill.</summary>
        string PriceText(PartKind kind, GeneBill pending);
        string ReshapeText { get; }
    }

    /// <summary>Land pricing: one pool of biomass pays for everything.</summary>
    public sealed class BiomassPricing : IGenePricing
    {
        public static int ReshapeCost => GeneCatalog.Instance.ReshapeCost;
        readonly GameSession _session;

        public BiomassPricing(GameSession session) => _session = session;

        /// <summary>Net biomass the bill takes; negative when it refunds.</summary>
        public static int Net(GeneBill bill)
        {
            int net = bill.ReshapeSteps * ReshapeCost;
            foreach (var k in bill.Added) net += PartCatalog.Info(k).Cost;
            foreach (var k in bill.Removed) net -= PartCatalog.Info(k).Cost / 2;
            return net;
        }

        public string WalletLabel => "Biomass available";
        public string WalletText(GeneBill pending) => (_session.Biomass - Net(pending)).ToString();
        public bool CanPay(GeneBill bill) => _session.Biomass >= Net(bill);
        public void Pay(GeneBill bill) => _session.Biomass -= Net(bill);

        public string BillText(GeneBill bill)
        {
            int net = Net(bill);
            return net == 0 ? "free" : net > 0 ? $"{net} biomass" : $"refund {-net}";
        }

        public string PriceText(PartKind kind, GeneBill pending) => PartCatalog.Info(kind).Cost.ToString();
        public string ReshapeText => $"{ReshapeCost} biomass a step";
    }

    /// <summary>Pool pricing: each part is built from its own mix of nutrients.</summary>
    public sealed class NutrientPricing : IGenePricing
    {
        public static readonly NutrientBag Reshape = new NutrientBag(2);
        readonly GameSession _session;

        public NutrientPricing(GameSession session) => _session = session;

        NutrientBag Held => _session.Nutrients;

        /// <summary>What the bill takes and what it gives back, kept apart so no nutrient goes negative.</summary>
        static (NutrientBag cost, NutrientBag refund) Split(GeneBill bill)
        {
            var cost = Reshape.Scaled(bill.ReshapeSteps);
            var refund = new NutrientBag(0);
            foreach (var k in bill.Added) cost += PartCatalog.Info(k).PoolCost;
            foreach (var k in bill.Removed) refund += PartCatalog.Info(k).PoolCost.Scaled(0.5f);
            return (cost, refund);
        }

        /// <summary>What the player would hold after paying the bill. Can dip below zero where it can't be paid.</summary>
        NutrientBag After(GeneBill bill)
        {
            var (cost, refund) = Split(bill);
            return Held + refund - cost;
        }

        public string WalletLabel => "Nutrients held";

        public string WalletText(GeneBill pending)
        {
            var after = After(pending);
            var parts = new System.Text.StringBuilder();
            foreach (var n in NutrientBag.All)
            {
                if (parts.Length > 0) parts.Append("  ");
                parts.Append($"<color=#{UnityEngine.ColorUtility.ToHtmlStringRGB(Palette.ForNutrient(n))}>{after[n]}{NutrientBag.Glyph(n)}</color>");
            }
            return parts.ToString();
        }

        public bool CanPay(GeneBill bill)
        {
            var (cost, refund) = Split(bill);
            return (Held + refund).Covers(cost);
        }

        public void Pay(GeneBill bill) => _session.Nutrients = After(bill);

        public string BillText(GeneBill bill)
        {
            var (cost, refund) = Split(bill);
            // Show the net per nutrient: what it costs, and separately what comes back.
            var owed = new NutrientBag(0);
            var back = new NutrientBag(0);
            foreach (var n in NutrientBag.All)
            {
                int d = cost[n] - refund[n];
                if (d > 0) owed[n] = d;
                else back[n] = -d;
            }
            if (owed.IsEmpty && back.IsEmpty) return "free";
            if (back.IsEmpty) return owed.ToRichText(names: false);
            if (owed.IsEmpty) return "refund " + back.ToRichText(names: false);
            return owed.ToRichText(names: false) + "   refund " + back.ToRichText(names: false);
        }

        public string PriceText(PartKind kind, GeneBill pending) => PartCatalog.Info(kind).PoolCost.ToRichText(After(pending), names: false);
        public string ReshapeText => $"{Reshape.Sugar} sugar a step";
    }
}
