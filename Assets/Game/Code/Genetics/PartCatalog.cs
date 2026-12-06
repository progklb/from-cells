namespace LongMemory
{
    /// <summary>Description of a gene family and how it reads in each stage. Tuned in the <see cref="GeneCatalog"/> asset.</summary>
    [System.Serializable]
    public sealed class PartInfo
    {
        public PartKind Kind;
        /// <summary>Price on land, in biomass.</summary>
        public int Cost;
        /// <summary>Price in the pool, where a part is built from particular nutrients.</summary>
        public NutrientBag PoolCost;
        public string CellName, CreatureName;
        [UnityEngine.TextArea(1, 3)] public string Blurb;
        /// <summary>What the part does in the tide, where it can work differently. Empty falls back to the blurb.</summary>
        [UnityEngine.Tooltip("What this gene does in the tide, shown in the genome editor there. Leave empty to use the blurb.")]
        [UnityEngine.TextArea(1, 3)] public string TideBlurb;
        /// <summary>A clue shown in the pool's editor while the part is still undiscovered.</summary>
        public string Clue;
        /// <summary>What one of these does to the body (twice over when paired).</summary>
        public Traits Mods;
        /// <summary>Grown as a mirrored pair.</summary>
        public bool Paired;
    }

    /// <summary>The gene families and where to read their details.</summary>
    public static class PartCatalog
    {
        public static readonly PartKind[] All = (PartKind[])System.Enum.GetValues(typeof(PartKind));
        public static PartInfo Info(PartKind kind) => GeneCatalog.Instance.Get(kind);

        /// <summary>What a newly hatched line can already build.</summary>
        public static PartKind[] Innate => GeneCatalog.Instance.Innate;
    }
}
