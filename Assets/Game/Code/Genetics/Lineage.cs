using System.Collections.Generic;

namespace LongMemory
{
    /// <summary>The behaviour you keep repeating hardens into who your descendants are.</summary>
    public enum Instinct { Undecided, Hunter, Grazer, Diplomat }

    /// <summary>A permanent record of how the player's line has lived. Drives instinct and epilogue.</summary>
    public sealed class Lineage
    {
        public int Generation = 1;
        public int Deaths, PlantsEaten, MeatEaten, Kills, Friendships;
        /// <summary>Your past forms, kept for the fossil record and the ending.</summary>
        public readonly List<Genome> Forms = new List<Genome>();

        readonly HashSet<PartKind> _known = new HashSet<PartKind>(PartCatalog.Innate);

        /// <summary>Raised the first time the line learns that a part is possible.</summary>
        public event System.Action<PartKind> Discovered;

        public IReadOnlyCollection<PartKind> Known => _known;
        public bool Knows(PartKind kind) => _known.Contains(kind);
        public bool KnowsEverything => _known.Count == PartCatalog.All.Length;

        /// <summary>Learns a part. Returns false if it was already known.</summary>
        public bool Discover(PartKind kind)
        {
            if (!_known.Add(kind)) return false;
            Discovered?.Invoke(kind);
            return true;
        }

        /// <summary>Learns one unknown part at random, or returns null when nothing is left to find.</summary>
        public PartKind? DiscoverAny(System.Random rng, System.Func<PartKind, bool> allowed = null)
        {
            var options = new List<PartKind>();
            foreach (var k in PartCatalog.All) if (!_known.Contains(k) && (allowed == null || allowed(k))) options.Add(k);
            if (options.Count == 0) return null;
            var pick = options[rng.Next(options.Count)];
            Discover(pick);
            return pick;
        }

        /// <summary>
        /// Quietly learns every part the body carries (a metamorphosis can grow parts the line never found),
        /// and leg pairs, which no walking line can be without.
        /// </summary>
        public void LearnCarried(Genome body)
        {
            foreach (var gene in body.Parts) _known.Add(gene.Kind);
            _known.Add(PartKind.Cilia);
        }

        /// <summary>Learns every part at once, for the debug controls and tests.</summary>
        public void LearnEverything()
        {
            foreach (var k in PartCatalog.All) _known.Add(k);
        }

        public Instinct Instinct
        {
            get
            {
                float hunter = MeatEaten * 0.5f + Kills * 2f;
                float grazer = PlantsEaten * 0.5f;
                float diplomat = Friendships * 8f;
                if (hunter + grazer + diplomat < 8f) return Instinct.Undecided;
                if (diplomat >= hunter && diplomat >= grazer) return Instinct.Diplomat;
                return hunter >= grazer ? Instinct.Hunter : Instinct.Grazer;
            }
        }

        public Traits Apply(Traits t)
        {
            switch (Instinct)
            {
                case Instinct.Hunter: t.Bite *= 1.25f; t.Speed *= 1.08f; break;
                case Instinct.Grazer: t.Armor += 0.08f; t.FrostGuard += 0.15f; t.HeatGuard += 0.15f; break;
                case Instinct.Diplomat: t.Charm += 0.3f; break;
            }
            return t;
        }

        public static string Describe(Instinct i)
        {
            switch (i)
            {
                case Instinct.Hunter: return "Hunter. Harder bites, quicker movement, a long list of enemies.";
                case Instinct.Grazer: return "Grazer. Tough hide, broad climate tolerance.";
                case Instinct.Diplomat: return "Diplomat. Other species listen when you call.";
                default: return "Undecided. No behaviour has hardened into instinct.";
            }
        }
    }
}
