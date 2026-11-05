using System;

namespace LongMemory
{
    /// <summary>The planet's side of things, in the dry voice of a long-running record.</summary>
    public static class PlanetLog
    {
        public static string ForMood(Mood mood, Random rng)
        {
            string[] set;
            switch (mood)
            {
                case Mood.Frost: set = new[] { "FROST. Metabolism slows. Insulated lineages hold on.", "FROST. Movement costs more. Food thins out.", "FROST. The planet is cooling again." }; break;
                case Mood.Scorch: set = new[] { "SCORCH. Exposure damage rising. Hard shells favoured.", "SCORCH. Surface temperatures climbing.", "SCORCH. Unprotected tissue is failing." }; break;
                case Mood.Bloom: set = new[] { "BLOOM. Primary production surging.", "BLOOM. Food is plentiful, briefly.", "BLOOM. Populations will overshoot." }; break;
                default: set = new[] { "MILD. Conditions stable, for now.", "MILD. A brief window of calm.", "MILD. The climate settles." }; break;
            }
            return set[rng.Next(set.Length)];
        }

        public static string ForDeath(int generation) => $"Line continues. Generation {generation} hatches.";
    }
}
