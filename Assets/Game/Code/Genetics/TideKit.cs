using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// What a genome lets the body do in the tide, at its current size. Every verb comes from a gene: jets
    /// dash, jaws snap and eat meat, a filter mouth takes in motes, and enough legs on a body big enough
    /// carry it out of the water. Plain C#, rebuilt whenever the genome or the size changes.
    /// </summary>
    public readonly struct TideKit
    {
        public readonly Traits Traits;
        /// <summary>Limbs that can carry the body on land: every cilium copy, read as a leg.</summary>
        public readonly int Legs;
        public readonly bool CanWalk;
        /// <summary>Filter mouths. Each one after the first sweeps motes in from further away.</summary>
        public readonly int Filters;

        public TideKit(Traits traits, int legs, bool canWalk, int filters = 0)
        {
            Traits = traits;
            Legs = legs;
            CanWalk = canWalk;
            Filters = filters;
        }

        public static TideKit Of(Genome genome, Traits traits, SizeClass size, int legsToWalk)
        {
            int legs = genome.Count(PartKind.Cilia);
            return new TideKit(traits, legs, size.CanLeaveWater && legs >= legsToWalk, genome.Count(PartKind.Filter));
        }

        public bool CanDash => Traits.CanDash;
        /// <summary>Jaws give a strike as well as a taste for meat.</summary>
        public bool CanSnap => Traits.EatsMeat;
        public bool EatsMotes => Traits.EatsPlants;
        public bool EatsCreatures => Traits.EatsMeat;
        public bool HasSpines => Traits.Thorns > 0f;
        public bool HasVenom => Traits.Venom > 0f;

        /// <summary>
        /// How far motes are drawn into the mouth, in body lengths. A filter mouth sweeps; each one after the
        /// first sweeps a wider path. A body with no filter only draws in grit, from closer.
        /// </summary>
        public float MoteReach(float filterReach, float sweep) =>
            Filters > 0 ? filterReach + sweep * (Filters - 1) : filterReach * 0.6f;

        /// <summary>Share of each hit the body shrugs off.</summary>
        public float Armour => Mathf.Clamp01(Traits.Armor);

        /// <summary>Why the body can't go ashore, or null if it can.</summary>
        public string WhyNotAshore(SizeClass size, int legsToWalk)
        {
            if (CanWalk) return null;
            if (!size.CanLeaveWater) return "Too small to carry yourself in air.";
            return $"It takes {legsToWalk} legs to walk. You have {Legs}.";
        }
    }
}
