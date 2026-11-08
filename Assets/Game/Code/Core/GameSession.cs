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
        public readonly PlanetIdentity Planet;
        public Genome Player = GenomeFactory.CreatePlayerStart();
        public int Biomass;
        /// <summary>The pool's currency. Parts there are built from particular nutrients.</summary>
        public NutrientBag Nutrients;
        /// <summary>The surface seed and landing site; the tribal stage returns to the same place.</summary>
        public int WorldSeed;
        public Vector3 Homeland;
        /// <summary>Whether the pool teaches as it goes. Set on the title screen.</summary>
        public bool Guidance = true;

        public GameSession(int seed)
        {
            Rng = new System.Random(seed);
            Planet = PlanetIdentity.Generate(new System.Random(seed ^ 0x5f3759df));
            Climate = new PlanetClimate(Rng, () => Planet.Profile.Lean);
            Species = new SpeciesRegistry(Chronicle);
            Species.Seed(Rng);
            Species.Befriended += _ => Lineage.Friendships++;
        }

        /// <summary>
        /// Fixes the planet's life to its pool once the title screen is left: how many species
        /// share it and how hard they remember.
        /// </summary>
        public void SettleWorld()
        {
            var profile = Planet.Profile;
            Species.Memory = profile.Memory;
            if (Species.All.Count != profile.Grazers + profile.Hunting) Species.Reseed(Rng, profile.Grazers, profile.Hunting);
        }

        public Traits PlayerTraits => Lineage.Apply(Player.ComputeTraits());

        /// <summary>Called between stages: records your form, reshapes you, and advances the world.</summary>
        public string TurnOfTheAge()
        {
            Lineage.Forms.Add(Player.Clone());
            // Whatever the pool's nutrients didn't become, the land receives as biomass.
            if (!Nutrients.IsEmpty)
            {
                Biomass += Nutrients.Total / 2;
                Nutrients = default;
            }
            string change = Metamorphosis.Apply(Player, Lineage.Instinct);
            Metamorphosis.EnsureMouth(Player);
            // The line keeps what it found and whatever its body now carries; the rest is still out there to unearth.
            Lineage.LearnCarried(Player);
            Species.EvolveAll(Rng, Climate.LastHarsh);
            Chronicle.Write(change);
            return change;
        }
    }
}
