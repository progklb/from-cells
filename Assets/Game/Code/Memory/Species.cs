using UnityEngine;

namespace LongMemory
{
    public enum Attitude { Vendetta, Grudge, Wary, Friendly, Allied }

    /// <summary>Another lineage on the planet. Evolves alongside you, and remembers you.</summary>
    public sealed class Species
    {
        public static float FriendlyAt => SpeciesSettings.Instance.FriendlyAt;
        public static float AlliedAt => SpeciesSettings.Instance.AlliedAt;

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

        public Attitude Attitude => AttitudeAt(Kinship);

        /// <summary>The attitude a species holds at a given kinship.</summary>
        public static Attitude AttitudeAt(float kinship)
        {
            if (kinship <= -AlliedAt) return Attitude.Vendetta;
            if (kinship <= -FriendlyAt) return Attitude.Grudge;
            if (kinship < FriendlyAt) return Attitude.Wary;
            return kinship < AlliedAt ? Attitude.Friendly : Attitude.Allied;
        }

        /// <summary>Kinship as a 0 to 1 gauge: empty at vendetta, half at neutral, full at alliance.</summary>
        public float Trust => Mathf.InverseLerp(-AlliedAt, AlliedAt, Kinship);

        /// <summary>Attacks on sight: anyone with a grudge, and hunters who don't know you yet.</summary>
        public bool IsHostile => Attitude <= Attitude.Grudge || (Niche == Niche.Hunter && Attitude == Attitude.Wary);
        public bool IsAlly => Attitude >= Attitude.Allied;

        public void Adjust(float delta) => Kinship = Mathf.Clamp(Kinship + delta, -1f, 1f);

        /// <summary>The kinship range of the attitude a given kinship falls in, lowest first.</summary>
        public static (float low, float high) Band(float kinship)
        {
            if (kinship <= -AlliedAt) return (-1f, -AlliedAt);
            if (kinship <= -FriendlyAt) return (-AlliedAt, -FriendlyAt);
            if (kinship < FriendlyAt) return (-FriendlyAt, FriendlyAt);
            return kinship < AlliedAt ? (FriendlyAt, AlliedAt) : (AlliedAt, 1f);
        }

        /// <summary>How far through its current attitude this species is, 0 to 1, towards the next warmer one.</summary>
        public float BandProgress
        {
            get
            {
                var (low, high) = Band(Kinship);
                return Mathf.InverseLerp(low, high, Kinship);
            }
        }

        /// <summary>
        /// A kinship change as a share of the attitude band it started in: what the player sees as "+7%".
        /// Each band is a step towards (or away from) the next attitude, so this is progress towards it.
        /// </summary>
        public static float BandShare(float before, float after)
        {
            var (low, high) = Band(before);
            return (after - before) / (high - low);
        }

        /// <summary>The attitude one step warmer, or null at alliance.</summary>
        public Attitude? Next => Attitude == Attitude.Allied ? (Attitude?)null : Attitude + 1;
    }
}
