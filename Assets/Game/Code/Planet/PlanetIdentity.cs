using Groundwork.Foundation;
using Groundwork.Names;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The planet's name and complexion. Each new world gets a slight colour cast and a pool
    /// character of its own, so no two runs look or play quite alike. The choices come from
    /// <see cref="PlanetSettings"/>.
    /// </summary>
    public sealed class PlanetIdentity
    {
        public string Name;
        /// <summary>What kind of pool this world has.</summary>
        public BiomeProfile Biome;
        /// <summary>Hue of the planet's colour cast, 0..1.</summary>
        public float Hue;

        static PlanetSettings Settings => PlanetSettings.Instance;

        public static PlanetIdentity Generate(System.Random rng)
        {
            var p = new PlanetIdentity();
            p.Reroll(rng);
            return p;
        }

        public void Reroll(System.Random rng)
        {
            Name = RandomName(rng);
            var biomes = Settings.Biomes;
            Biome = biomes[rng.Next(biomes.Count)];
            Hue = Mathf.Repeat(Biome.Hue + ((float)rng.NextDouble() * 2f - 1f) * Settings.HueJitter, 1f);
        }

        public static string RandomName(System.Random rng)
        {
            var s = Settings;
            // Made afresh each time, so that edits in the Inspector count at once.
            return new Grammar().Add("planet", "{head}{tail}{suffix}")
                .Add("head", s.Heads).Add("tail", s.Tails).Add("suffix", s.Suffixes)
                .Invent(new Rng(rng.Next()), "planet");
        }

        /// <summary>The colour the whole world is gently pushed towards.</summary>
        public Color Tint => Color.HSVToRGB(Hue, 0.45f, 0.85f);

        /// <summary>The planet as seen from space: ocean and land tones.</summary>
        public Color Ocean => Color.HSVToRGB(Mathf.Repeat(Hue + 0.02f, 1f), 0.55f, 0.55f);
        public Color Land => Color.Lerp(new Color(0.55f, 0.48f, 0.38f), Color.HSVToRGB(Hue, 0.3f, 0.5f), 0.25f);

        public string BiomeBlurb => Biome.Blurb;
    }
}
