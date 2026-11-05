using UnityEngine;

namespace LongMemory
{
    /// <summary>Everything that persists across stages: this is the "save file" of one playthrough.</summary>
    public sealed class GameSession
    {
        public readonly System.Random Rng;
        public readonly Chronicle Chronicle = new Chronicle();
        public readonly Lineage Lineage = new Lineage();
        public readonly SpeciesRegistry Species;
        public readonly PlanetClimate Climate;
        public Genome Player = GenomeFactory.CreatePlayerStart();
        public int Biomass;
        /// <summary>The surface seed and landing site; the tribal stage returns to the same place.</summary>
        public int WorldSeed;
        public Vector3 Homeland;

        public GameSession(int seed)
        {
            Rng = new System.Random(seed);
            Climate = new PlanetClimate(Rng);
            Species = new SpeciesRegistry(Chronicle);
            Species.Seed(Rng);
            Species.Befriended += _ => Lineage.Friendships++;
        }

        public Traits PlayerTraits => Lineage.Apply(Player.ComputeTraits());

        /// <summary>Called between stages: records your form, reshapes you, and advances the world.</summary>
        public string TurnOfTheAge()
        {
            Lineage.Forms.Add(Player.Clone());
            string change = Metamorphosis.Apply(Player, Lineage.Instinct);
            Metamorphosis.EnsureMouth(Player);
            Species.EvolveAll(Rng, Climate.LastHarsh);
            Chronicle.Write(change);
            return change;
        }
    }
}
