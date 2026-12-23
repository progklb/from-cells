using System;
using System.Collections.Generic;
using System.Linq;
using Groundwork.Foundation;
using Groundwork.Names;
using Random = System.Random;

namespace LongMemory
{
    /// <summary>
    /// The planet's long memory. Every kindness and meal is recorded here,
    /// and the same species carry that history from the pool to the tribal age.
    /// </summary>
    public sealed class SpeciesRegistry
    {
        static float KillKinship => SpeciesSettings.Instance.KillKinship;
        static float KillPopulation => SpeciesSettings.Instance.KillPopulation;
        static float KinshipSpreadToOthers => SpeciesSettings.Instance.KinshipSpreadToOthers;

        readonly List<Species> _all = new List<Species>();
        readonly Chronicle _chronicle;

        /// <summary>Raised with a line of narration when something noteworthy changes.</summary>
        public event Action<string> Remarked;
        /// <summary>Raised the moment a species first counts you as a friend.</summary>
        public event Action<Species> Befriended;
        /// <summary>Raised when something you did changed how a species sees you, with its kinship before the change.</summary>
        public event Action<Species, float> Shifted;

        public IReadOnlyList<Species> All => _all;
        public IEnumerable<Species> Living => _all.Where(s => !s.Extinct);

        public SpeciesRegistry(Chronicle chronicle) => _chronicle = chronicle;

        /// <summary>Multiplies how far each kill or kindness moves a species. Small, quiet worlds remember harder.</summary>
        public float Memory { get; set; } = 1f;

        /// <summary>Replaces the planet's species with a fresh set of the given size.</summary>
        public void Reseed(Random rng, int grazers, int hunters)
        {
            _all.Clear();
            Seed(rng, grazers, hunters);
        }

        public void Seed(Random rng, int grazers = 3, int hunters = 2)
        {
            var names = new NameBook();
            var nameRng = new Rng(rng.Next());
            void Add(Niche niche)
            {
                string name = names.Take(() => NameForge.Next(nameRng));
                _all.Add(new Species(name, niche, GenomeFactory.CreateWild(rng, niche, name), rng.Next()));
            }
            for (int i = 0; i < grazers; i++) Add(Niche.Grazer);
            for (int i = 0; i < hunters; i++) Add(Niche.Hunter);
        }

        public void RecordKill(Species s)
        {
            Attitude before = s.Attitude;
            float kinship = s.Kinship;
            s.EatenByYou++;
            s.Adjust(KillKinship * Memory);
            s.Population = Math.Max(0f, s.Population - KillPopulation);
            foreach (var other in Living) if (other != s) other.Adjust(KinshipSpreadToOthers * Memory);
            Shifted?.Invoke(s, kinship);

            if (s.Extinct)
                Remark($"EXTINCTION. {s.Name}: last individual consumed by your line.");
            else if (s.Attitude < before && s.Attitude <= Attitude.Grudge)
                Remark(s.Attitude == Attitude.Vendetta
                    ? $"{s.Name}: VENDETTA. Inherited hostility toward your line."
                    : $"{s.Name}: grudge recorded.");
        }

        /// <summary>A small continuous kindness, such as a serenade. Doesn't count as a separate act.</summary>
        public void RecordKindnessQuietly(Species s, float amount)
        {
            s.FriendlyActs--;
            RecordKindness(s, amount);
        }

        public void RecordKindness(Species s, float amount)
        {
            Attitude before = s.Attitude;
            float kinship = s.Kinship;
            s.FriendlyActs++;
            s.Adjust(amount * Memory);
            Shifted?.Invoke(s, kinship);
            if (s.Attitude > before && s.Attitude >= Attitude.Friendly)
            {
                if (before < Attitude.Friendly) Befriended?.Invoke(s);
                Remark(s.Attitude == Attitude.Allied
                    ? $"{s.Name}: allied with your line."
                    : $"{s.Name}: tolerance established.");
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
                    Remark($"{s.Name}: spines and plating evolved under predation.");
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
