using UnityEngine;
using Random = System.Random;

namespace LongMemory
{
    public enum Niche { Grazer, Hunter }

    /// <summary>Creates starting and wild genomes.</summary>
    public static class GenomeFactory
    {
        public static Genome CreatePlayerStart() => new Genome
        {
            Name = "Your Lineage",
            Primary = new Color(0.36f, 0.68f, 0.62f),
            Secondary = new Color(0.85f, 0.76f, 0.6f),
            Parts = { new PartGene(PartKind.Filter, 0f), new PartGene(PartKind.Flagellum, 1f) },
        };

        public static Genome CreateWild(Random rng, Niche niche, string name)
        {
            float hue = (float)rng.NextDouble();
            var g = new Genome
            {
                Name = name,
                Primary = Color.HSVToRGB(hue, Mathf.Lerp(0.3f, 0.5f, (float)rng.NextDouble()), Mathf.Lerp(0.6f, 0.8f, (float)rng.NextDouble())),
                Secondary = Color.HSVToRGB(Mathf.Repeat(hue + 0.45f, 1f), 0.3f, 0.85f),
                Length = Mathf.Lerp(0.95f, 1.6f, (float)rng.NextDouble()),
            };
            for (int i = 0; i < g.Girth.Length; i++)
                g.Girth[i] = Mathf.Clamp(g.Girth[i] * Mathf.Lerp(0.8f, 1.25f, (float)rng.NextDouble()), 0.35f, 1.5f);

            g.Parts.Add(new PartGene(niche == Niche.Hunter ? PartKind.Jaw : PartKind.Filter, 0f));
            g.Parts.Add(new PartGene(PartKind.Flagellum, 1f));
            g.Parts.Add(new PartGene(PartKind.Cilia, 0.55f));
            if (rng.NextDouble() < 0.6) g.Parts.Add(new PartGene(PartKind.Cilia, 0.8f));
            if (niche == Niche.Hunter) g.Parts.Add(new PartGene(PartKind.Spike, 0.3f, 0.2f));
            else if (rng.NextDouble() < 0.5) g.Parts.Add(new PartGene(PartKind.Shell, 0.6f, 0.7f));
            // Hunters lunge; some grazers can bolt. Without jets a cell cannot dash at all.
            if (niche == Niche.Hunter || rng.NextDouble() < 0.5) g.Parts.Add(new PartGene(PartKind.Jet, 0.85f, 0f, 1f, false));
            return g;
        }
    }
}
