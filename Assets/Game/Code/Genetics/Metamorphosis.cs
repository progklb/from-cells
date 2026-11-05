using UnityEngine;

namespace Gloop
{
    /// <summary>
    /// The moment one life becomes the next. How you lived physically reshapes the genome,
    /// which is why a predator cell and a grazer cell walk out of the sea as different animals.
    /// </summary>
    public static class Metamorphosis
    {
        public static string Apply(Genome g, Instinct instinct)
        {
            switch (instinct)
            {
                case Instinct.Hunter:
                    Scale(g, PartKind.Jaw, 1.25f);
                    AddIfMissing(g, new PartGene(PartKind.Jaw, 0f));
                    g.Length = Mathf.Min(g.Length * 1.2f, 2.2f);
                    Reshape(g, 0.9f);
                    return "Generations of the chase have stretched you long and lean, with jaws to match.";
                case Instinct.Grazer:
                    Scale(g, PartKind.Filter, 1.2f);
                    AddIfMissing(g, new PartGene(PartKind.Shell, 0.5f, 0.8f));
                    Reshape(g, 1.2f);
                    return "All that grazing has left you broad, armoured and deeply content.";
                case Instinct.Diplomat:
                    AddIfMissing(g, new PartGene(PartKind.Lure, 0.15f, 1f));
                    return "All that friendliness has sprouted a glowing crest. Everybody loves it.";
                default:
                    return "Nothing has quite stuck yet. Your line stays nicely flexible.";
            }
        }

        /// <summary>Whatever the player did in the editor, a body must be able to eat something.</summary>
        public static void EnsureMouth(Genome g)
        {
            if (!g.Has(PartKind.Filter) && !g.Has(PartKind.Jaw))
                g.Parts.Add(new PartGene(PartKind.Filter, 0f));
        }

        static void Scale(Genome g, PartKind kind, float factor)
        {
            for (int i = 0; i < g.Parts.Count; i++)
            {
                if (g.Parts[i].Kind != kind) continue;
                var p = g.Parts[i];
                p.Size *= factor;
                g.Parts[i] = p;
            }
        }

        static void Reshape(Genome g, float girthFactor)
        {
            for (int i = 0; i < g.Girth.Length; i++) g.Girth[i] = Mathf.Clamp(g.Girth[i] * girthFactor, 0.35f, 1.6f);
        }

        static void AddIfMissing(Genome g, PartGene gene)
        {
            if (!g.Has(gene.Kind) && g.Parts.Count < Genome.MaxParts) g.Parts.Add(gene);
        }
    }
}
