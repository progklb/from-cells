using Groundwork.Foundation;
using Groundwork.Names;

namespace LongMemory
{
    /// <summary>Generates plausible taxon names; you'll be seeing them for three stages.</summary>
    public static class NameForge
    {
        static readonly Grammar Names = new Grammar().Add("taxon", "{head}{tail}")
            .Add("head", "Thal", "Mor", "Oss", "Vel", "Kry", "Nem", "Sar", "Ith", "Bal", "Quor", "Tes", "Ael", "Dra", "Hel", "Cor", "Lys", "Pyr", "Ner")
            .Add("tail", "ix", "ane", "uri", "ith", "ora", "eth", "ids", "on", "ae", "ans", "ites", "ula");

        public static string Next(Rng rng) => Names.Invent(rng, "taxon");
    }
}
