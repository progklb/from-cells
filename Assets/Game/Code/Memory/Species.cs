using UnityEngine;

namespace LongMemory
{
    public enum Attitude { Vendetta, Grudge, Wary, Friendly, Allied }

    /// <summary>Another lineage on the planet. Evolves alongside you, and remembers you.</summary>
    public sealed class Species
    {
        public readonly string Name;
        public readonly Niche Niche;
        public readonly int Seed;
        public Genome Genome;
        /// <summary>-1 (blood feud) to +1 (family).</summary>
        public float Kinship;
        /// <summary>0..1. At zero the species is gone for good.</summary>
        public float Population = 1f;
        public int EatenByYou;
        public int FriendlyActs;

        public Species(string name, Niche niche, Genome genome, int seed)
        {
            Name = name;
            Niche = niche;
            Genome = genome;
            Seed = seed;
        }

        public bool Extinct => Population <= 0f;

        public Attitude Attitude
        {
            get
            {
                if (Kinship <= -0.7f) return Attitude.Vendetta;
                if (Kinship <= -0.25f) return Attitude.Grudge;
                if (Kinship < 0.25f) return Attitude.Wary;
                return Kinship < 0.7f ? Attitude.Friendly : Attitude.Allied;
            }
        }

        /// <summary>Attacks on sight: anyone with a grudge, and hunters who don't know you yet.</summary>
        public bool IsHostile => Attitude <= Attitude.Grudge || (Niche == Niche.Hunter && Attitude == Attitude.Wary);
        public bool IsAlly => Attitude >= Attitude.Allied;

        public void Adjust(float delta) => Kinship = Mathf.Clamp(Kinship + delta, -1f, 1f);
    }
}
