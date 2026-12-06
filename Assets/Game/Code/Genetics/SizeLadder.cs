using System;
using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// One step on the way up in the tide: how big the body is, how many genes it has room for, what growing
    /// into it costs, and how its genes are read at that scale. A soft body grows cilia and mandibles; a
    /// jointed one reads the same genes as legs and claws.
    /// </summary>
    [Serializable]
    public sealed class SizeClass
    {
        [Tooltip("The name of this size, shown when you grow into it.")]
        public string Title = "Protocell";
        [Tooltip("A short line under the title.")]
        public string Epithet = "A membrane with an appetite";
        [Tooltip("A few sentences for the summary panel.")]
        [TextArea(2, 4)] public string Blurb = "";
        [Tooltip("How big a body this size is, in everyday terms, for the field guide entry. Leave empty to say nothing.")]
        public string Likeness = "";
        [Tooltip("Body length in metres. The whole view is framed around it.")]
        public float Size = 0.3f;
        [Tooltip("How many genes a body of this size has room for.")]
        public int GeneRoom = 4;
        [Tooltip("Nutrients spent to grow into this size. The first size is free.")]
        public NutrientBag GrowCost;
        [Tooltip("Whether bodies of this size are jointed: cilia read as legs, mandibles as claws, a tail whip as a fan.")]
        public bool Jointed;
        [Tooltip("Number of body segments, head to tail.")]
        [Range(1, 9)] public int Segments = 1;
        [Tooltip("Whether a body this size can carry itself out of the water, given enough legs.")]
        public bool CanLeaveWater;
    }

    /// <summary>
    /// The player's place on the ladder of sizes. Growing is a choice paid for in nutrients, like any gene,
    /// and each size gives the body room for more genes. Plain C#: the stage shows it, this decides it.
    /// </summary>
    public sealed class SizeLadder
    {
        readonly IReadOnlyList<SizeClass> _sizes;

        /// <summary>Raised after the body grows, with the new size's index.</summary>
        public event Action<int> Grew;

        public SizeLadder(IReadOnlyList<SizeClass> sizes)
        {
            if (sizes == null || sizes.Count == 0) throw new ArgumentException("A ladder needs at least one size.");
            _sizes = sizes;
        }

        public int Index { get; private set; }
        public int Count => _sizes.Count;
        public SizeClass Current => _sizes[Index];
        public SizeClass Next => IsFinal ? null : _sizes[Index + 1];
        public bool IsFinal => Index == _sizes.Count - 1;

        /// <summary>Body length in metres.</summary>
        public float Size => Current.Size;

        /// <summary>Whether these nutrients would pay for the next size.</summary>
        public bool CanGrow(NutrientBag held) => !IsFinal && held.Covers(Next.GrowCost);

        /// <summary>
        /// How close these nutrients come to paying for the next size, 0 to 1: each nutrient counts only up
        /// to what the cost asks of it, so a hoard of sugar does not hide a lack of protein.
        /// </summary>
        public float Readiness(NutrientBag held)
        {
            if (IsFinal) return 1f;
            var cost = Next.GrowCost;
            if (cost.Total <= 0) return 1f;
            int have = 0;
            foreach (var n in NutrientBag.All) have += Mathf.Min(Mathf.Max(0, held[n]), cost[n]);
            return have / (float)cost.Total;
        }

        /// <summary>Grows into the next size, taking its cost from the bag. Returns false if it can't.</summary>
        public bool Grow(ref NutrientBag held)
        {
            if (!CanGrow(held)) return false;
            held -= Next.GrowCost;
            Index++;
            Grew?.Invoke(Index);
            return true;
        }

        /// <summary>Jumps straight to a size, free, for the debug controls and tests.</summary>
        public void Set(int index)
        {
            index = Mathf.Clamp(index, 0, _sizes.Count - 1);
            if (index == Index) return;
            Index = index;
            Grew?.Invoke(Index);
        }
    }

    /// <summary>Who may eat whom: decided by size alone, so a glance at two bodies tells you.</summary>
    public static class SizeRules
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        /// <summary>Whether an eater of one size can swallow a body of another just by touching it.</summary>
        public static bool CanEat(float eater, float food) => food <= eater * Tuning.EatRatio;

        /// <summary>Whether a body is big enough to hunt one of the other size.</summary>
        public static bool Threatens(float hunter, float prey) => hunter >= prey * Tuning.ThreatRatio;

        /// <summary>Whether a jaw strike can kill a body of the other size.</summary>
        public static bool CanSnap(float eater, float food) => food <= eater * Tuning.SnapRatio;

        /// <summary>Protein from eating a body: bigger meals are worth more.</summary>
        public static int Meal(float eater, float food) =>
            Mathf.Max(1, Mathf.RoundToInt(Tuning.MealProtein * Mathf.Clamp(food / Mathf.Max(0.001f, eater), 0.1f, 2f) * 2f));
    }
}
