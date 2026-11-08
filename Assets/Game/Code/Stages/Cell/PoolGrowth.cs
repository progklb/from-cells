using System;

namespace LongMemory
{
    /// <summary>One size class in the pool. Growing into the next is the pool's level-up. Tuned in <see cref="PoolSettings"/>.</summary>
    [Serializable]
    public sealed class PoolTier
    {
        public string Numeral, Name;
        [UnityEngine.TextArea(1, 3)] public string Arrival;
        /// <summary>World scale at this tier: you, your food and your rivals are all this much larger.</summary>
        public float Scale = 1f;
        /// <summary>Growth needed to outgrow this tier.</summary>
        public int Need = 24;
        /// <summary>How many genes a body this size has room for.</summary>
        public int Capacity = 4;
        /// <summary>Expected formations per chunk at this size, before the planet's biome reshapes them.</summary>
        public PoolOdds Odds = new PoolOdds();
    }

    /// <summary>
    /// Growth through the pool. Everything you eat adds growth; filling a tier makes you visibly
    /// larger, gives the body room for more genes, and opens deeper, stranger water.
    /// </summary>
    public sealed class PoolGrowth
    {
        public static PoolTier[] Tiers => PoolSettings.Instance.Tiers;

        public int Index { get; private set; }
        /// <summary>Growth within the current tier.</summary>
        public float Progress { get; private set; }

        /// <summary>Raised with the new tier index when the line outgrows a tier.</summary>
        public event Action<int> Grew;
        /// <summary>Raised once, when the final tier is full: the shore can be found.</summary>
        public event Action Matured;

        public PoolTier Current => Tiers[Index];
        public bool IsFinal => Index == Tiers.Length - 1;
        public bool IsMature { get; private set; }
        public float Fill => Math.Min(1f, Progress / Current.Need);

        /// <summary>Growth points a nutrient is worth. Meat is dense; grit is mostly filler.</summary>
        public static int Worth(Nutrient n)
        {
            switch (n)
            {
                case Nutrient.Protein: return 3;
                case Nutrient.Lumen: return 2;
                default: return 1;
            }
        }

        public void Add(float points)
        {
            if (IsMature) return;
            Progress += points;
            while (Progress >= Current.Need)
            {
                if (IsFinal)
                {
                    Progress = Current.Need;
                    IsMature = true;
                    Matured?.Invoke();
                    return;
                }
                Progress -= Current.Need;
                Index++;
                Grew?.Invoke(Index);
            }
        }

        /// <summary>Losing a generation costs some of this tier's growth, never a whole tier.</summary>
        public void Setback(float fraction)
        {
            if (!IsMature) Progress *= 1f - fraction;
        }
    }
}
