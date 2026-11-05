using System;

namespace LongMemory
{
    /// <summary>Generates plausible taxon names; you'll be seeing them for three stages.</summary>
    public static class NameForge
    {
        static readonly string[] Heads = { "Thal", "Mor", "Oss", "Vel", "Kry", "Nem", "Sar", "Ith", "Bal", "Quor", "Tes", "Ael", "Dra", "Hel", "Cor", "Lys", "Pyr", "Ner" };
        static readonly string[] Tails = { "ix", "ane", "uri", "ith", "ora", "eth", "ids", "on", "ae", "ans", "ites", "ula" };

        public static string Next(Random rng) => Heads[rng.Next(Heads.Length)] + Tails[rng.Next(Tails.Length)];
    }
}
