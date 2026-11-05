using System;
using System.Collections.Generic;
using System.Linq;
using Random = System.Random;

namespace Gloop
{
    /// <summary>
    /// The planet's long memory. Every kindness and meal is recorded here,
    /// and the same species carry that history from the pool to the tribal age.
    /// </summary>
    public sealed class SpeciesRegistry
    {
        const float KillKinship = -0.12f;
        const float KillPopulation = 0.035f;
        const float KinshipSpreadToOthers = -0.01f;

        readonly List<Species> _all = new List<Species>();
        readonly Chronicle _chronicle;

        /// <summary>Raised with a line of narration when something noteworthy changes.</summary>
        public event Action<string> Remarked;
        /// <summary>Raised the moment a species first counts you as a friend.</summary>
        public event Action<Species> Befriended;

        public IReadOnlyList<Species> All => _all;
        public IEnumerable<Species> Living => _all.Where(s => !s.Extinct);

        public SpeciesRegistry(Chronicle chronicle) => _chronicle = chronicle;

        public void Seed(Random rng, int grazers = 3, int hunters = 2)
        {
            var used = new HashSet<string>();
            void Add(Niche niche)
            {
                string name;
                do name = NameForge.Next(rng); while (!used.Add(name));
                _all.Add(new Species(name, niche, GenomeFactory.CreateWild(rng, niche, name), rng.Next()));
            }
            for (int i = 0; i < grazers; i++) Add(Niche.Grazer);
            for (int i = 0; i < hunters; i++) Add(Niche.Hunter);
        }

        public void RecordKill(Species s)
        {
            Attitude before = s.Attitude;
            s.EatenByYou++;
            s.Adjust(KillKinship);
            s.Population = Math.Max(0f, s.Population - KillPopulation);
            foreach (var other in Living) if (other != s) other.Adjust(KinshipSpreadToOthers);

            if (s.Extinct)
                Remark($"The {s.Name} are gone. You ate the last one. I'll be keeping that on file.");
            else if (s.Attitude < before && s.Attitude <= Attitude.Grudge)
                Remark(s.Attitude == Attitude.Vendetta
                    ? $"The {s.Name} have sworn a VENDETTA. Their grandchildren will know your name."
                    : $"The {s.Name} hold a grudge against you now.");
        }

        public void RecordKindness(Species s, float amount)
        {
            Attitude before = s.Attitude;
            s.FriendlyActs++;
            s.Adjust(amount);
            if (s.Attitude > before && s.Attitude >= Attitude.Friendly)
            {
                if (before < Attitude.Friendly) Befriended?.Invoke(s);
                Remark(s.Attitude == Attitude.Allied
                    ? $"The {s.Name} consider you family now."
                    : $"The {s.Name} have warmed to you.");
            }
        }

        /// <summary>
        /// Advance everyone one age. Hunted species arm up, befriended ones grow pretty,
        /// and all of them adapt to the planet's recent moods.
        /// </summary>
        public void EvolveAll(Random rng, Mood recentMood)
        {
            foreach (var s in Living)
            {
                var g = s.Genome = s.Genome.Clone();
                if (s.EatenByYou >= 3)
                {
                    AddPart(g, new PartGene(PartKind.Spike, Lerp(rng, 0.2f, 0.7f), 0.5f));
                    AddPart(g, new PartGene(PartKind.Shell, Lerp(rng, 0.3f, 0.8f), 0.8f));
                    Remark($"The {s.Name} grew spikes and plating. I wonder why.");
                }
                if (s.Attitude >= Attitude.Friendly) AddPart(g, new PartGene(PartKind.Lure, 0.1f, 1f));
                if (recentMood == Mood.Frost) AddPart(g, new PartGene(PartKind.Fuzz, Lerp(rng, 0.2f, 0.8f), 0.9f));
                if (recentMood == Mood.Scorch) AddPart(g, new PartGene(PartKind.Shell, Lerp(rng, 0.2f, 0.8f), 0.9f));
                s.Population = Math.Min(1f, s.Population + 0.25f);
            }
        }

        public Species Pick(Random rng, Func<Species, bool> filter = null)
        {
            var pool = Living.Where(s => filter == null || filter(s)).ToList();
            return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
        }

        /// <summary>The species with the strongest feelings about you, most intense first.</summary>
        public List<Species> MostInvolved(int count) =>
            Living.OrderByDescending(s => Math.Abs(s.Kinship) + s.EatenByYou * 0.01f).Take(count).ToList();

        void Remark(string line)
        {
            _chronicle.Write(line);
            Remarked?.Invoke(line);
        }

        static void AddPart(Genome g, PartGene gene)
        {
            if (g.Parts.Count < Genome.MaxParts) g.Parts.Add(gene);
        }

        static float Lerp(Random rng, float a, float b) => a + (b - a) * (float)rng.NextDouble();
    }
}
