using UnityEngine;

namespace LongMemory
{
    /// <summary>The character of a pool: which formations and life dominate it.</summary>
    public enum PoolBiome { Basalt, Glacial, Kelp, Vent }

    /// <summary>
    /// The planet's name and complexion. Each new world gets a slight colour cast and a pool
    /// character of its own, so no two runs look or play quite alike.
    /// </summary>
    public sealed class PlanetIdentity
    {
        static readonly string[] Heads = { "Ossa", "Ker", "Vael", "Thul", "Mira", "Saur", "Ione", "Hesk", "Calla", "Drav", "Nyx", "Orr", "Tess", "Umbra", "Ves", "Alder", "Brin", "Corv" };
        static readonly string[] Tails = { "a", "is", "ene", "ar", "ith", "on", "ae", "ul", "ora", "eth", "yx", "ium" };
        static readonly string[] Suffixes = { "", "", "", " II", " IV", " Minor", " Prime", "-7", "-12" };

        public string Name;
        public PoolBiome Biome;
        /// <summary>Hue of the planet's colour cast, 0..1.</summary>
        public float Hue;

        public static PlanetIdentity Generate(System.Random rng)
        {
            var p = new PlanetIdentity();
            p.Reroll(rng);
            return p;
        }

        public void Reroll(System.Random rng)
        {
            Name = RandomName(rng);
            Biome = (PoolBiome)rng.Next(4);
            Hue = Mathf.Repeat(BiomeHue(Biome) + ((float)rng.NextDouble() - 0.5f) * 0.12f, 1f);
        }

        public static string RandomName(System.Random rng) =>
            Heads[rng.Next(Heads.Length)] + Tails[rng.Next(Tails.Length)] + Suffixes[rng.Next(Suffixes.Length)];

        /// <summary>The colour the whole world is gently pushed towards.</summary>
        public Color Tint => Color.HSVToRGB(Hue, 0.45f, 0.85f);

        /// <summary>The planet as seen from space: ocean and land tones.</summary>
        public Color Ocean => Color.HSVToRGB(Mathf.Repeat(Hue + 0.02f, 1f), 0.55f, 0.55f);
        public Color Land => Color.Lerp(new Color(0.55f, 0.48f, 0.38f), Color.HSVToRGB(Hue, 0.3f, 0.5f), 0.25f);

        static float BiomeHue(PoolBiome b)
        {
            switch (b)
            {
                case PoolBiome.Glacial: return 0.55f;
                case PoolBiome.Kelp: return 0.36f;
                case PoolBiome.Vent: return 0.05f;
                default: return 0.72f;
            }
        }

        public string BiomeBlurb
        {
            get
            {
                switch (Biome)
                {
                    case PoolBiome.Glacial: return "Glacial pool. Ice formations, cold water, minerals locked in crystal.";
                    case PoolBiome.Kelp: return "Kelp pool. Dense plant life and drifting light.";
                    case PoolBiome.Vent: return "Vent pool. Hot springs in the dark, rich in minerals.";
                    default: return "Basalt pool. Broken rock, strong currents.";
                }
            }
        }
    }
}
