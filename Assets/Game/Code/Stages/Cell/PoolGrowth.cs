using System;

namespace LongMemory
{
    /// <summary>One size class in the pool. Growing into the next is the pool's level-up.</summary>
    public sealed class PoolTier
    {
        public readonly string Numeral, Name, Arrival;
        /// <summary>World scale at this tier: you, your food and your rivals are all this much larger.</summary>
        public readonly float Scale;
        /// <summary>Growth needed to outgrow this tier.</summary>
        public readonly int Need;
        /// <summary>How many genes a body this size has room for.</summary>
        public readonly int Capacity;

        public PoolTier(string numeral, string name, float scale, int need, int capacity, string arrival)
        {
            Numeral = numeral;
            Name = name;
            Scale = scale;
            Need = need;
            Capacity = capacity;
            Arrival = arrival;
        }
    }

    /// <summary>
    /// Growth through the pool. Everything you eat adds growth; filling a tier makes you visibly
    /// larger, gives the body room for more genes, and opens deeper, stranger water.
    /// </summary>
    public sealed class PoolGrowth
    {
        public static readonly PoolTier[] Tiers =
        {
            new PoolTier("I", "The film", 1f, 24, 4, "A thin film of life on warm water."),
            new PoolTier("II", "The shallows", 1.6f, 38, 6, "The shallows. Larger cells, plant life, the first currents."),
            new PoolTier("III", "The kelp", 2.5f, 52, 9, "The kelp. Drifting bells sting whatever brushes them."),
            new PoolTier("IV", "The deep", 3.6f, 66, 12, "The deep. Heat rises from vents, and very large things move past."),
        };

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
