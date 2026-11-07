namespace LongMemory
{
    /// <summary>How the genome editor charges for changes. The pool and the land pay in different currencies.</summary>
    public interface IGenePricing
    {
        string WalletLabel { get; }
        /// <summary>Rich text describing what the player holds.</summary>
        string WalletText { get; }
        bool CanAfford(PartKind kind);
        void Charge(PartKind kind);
        /// <summary>Removing a part refunds half of what it cost.</summary>
        void Refund(PartKind kind);
        /// <summary>Rich text price, coloured red where the player falls short.</summary>
        string PriceText(PartKind kind);
        bool CanAffordReshape { get; }
        void ChargeReshape();
        string ReshapeText { get; }
    }

    /// <summary>Land pricing: one pool of biomass pays for everything.</summary>
    public sealed class BiomassPricing : IGenePricing
    {
        public const int ReshapeCost = 2;
        readonly GameSession _session;

        public BiomassPricing(GameSession session) => _session = session;

        public string WalletLabel => "Biomass available";
        public string WalletText => _session.Biomass.ToString();
        public bool CanAfford(PartKind kind) => _session.Biomass >= PartCatalog.Info(kind).Cost;
        public void Charge(PartKind kind) => _session.Biomass -= PartCatalog.Info(kind).Cost;
        public void Refund(PartKind kind) => _session.Biomass += PartCatalog.Info(kind).Cost / 2;
        public string PriceText(PartKind kind) => PartCatalog.Info(kind).Cost.ToString();
        public bool CanAffordReshape => _session.Biomass >= ReshapeCost;
        public void ChargeReshape() => _session.Biomass -= ReshapeCost;
        public string ReshapeText => $"{ReshapeCost} biomass each";
    }

    /// <summary>Pool pricing: each part is built from its own mix of nutrients.</summary>
    public sealed class NutrientPricing : IGenePricing
    {
        public static readonly NutrientBag Reshape = new NutrientBag(2);
        readonly GameSession _session;

        public NutrientPricing(GameSession session) => _session = session;

        NutrientBag Held => _session.Nutrients;

        public string WalletLabel => "Nutrients held";
        public string WalletText
        {
            get
            {
                var parts = new System.Text.StringBuilder();
                foreach (var n in NutrientBag.All)
                {
                    if (parts.Length > 0) parts.Append("  ");
                    parts.Append($"<color=#{UnityEngine.ColorUtility.ToHtmlStringRGB(Palette.ForNutrient(n))}>{Held[n]}{NutrientBag.Glyph(n)}</color>");
                }
                return parts.ToString();
            }
        }

        public bool CanAfford(PartKind kind) => Held.Covers(PartCatalog.Info(kind).PoolCost);
        public void Charge(PartKind kind) => _session.Nutrients -= PartCatalog.Info(kind).PoolCost;
        public void Refund(PartKind kind) => _session.Nutrients += PartCatalog.Info(kind).PoolCost.Scaled(0.5f);
        public string PriceText(PartKind kind) => PartCatalog.Info(kind).PoolCost.ToRichText(Held, names: false);
        public bool CanAffordReshape => Held.Covers(Reshape);
        public void ChargeReshape() => _session.Nutrients -= Reshape;
        public string ReshapeText => $"{Reshape.Sugar} sugar each";
    }
}
