using System.Collections.Generic;
using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>How planets are named, which kinds of pool they can have, and how their climate behaves.</summary>
    [CreateAssetMenu(menuName = "From Cells/Planet Settings", fileName = "PlanetSettings")]
    public sealed class PlanetSettings : SettingsAsset<PlanetSettings>
    {
        [Header("Names: a head, a tail, and sometimes a suffix")]
        public string[] Heads = { "Ossa", "Ker", "Vael", "Thul", "Mira", "Saur", "Ione", "Hesk", "Calla", "Drav", "Nyx", "Orr", "Tess", "Umbra", "Ves", "Alder", "Brin", "Corv" };
        public string[] Tails = { "a", "is", "ene", "ar", "ith", "on", "ae", "ul", "ora", "eth", "yx", "ium" };
        [Tooltip("Empty entries make an unsuffixed name more likely.")]
        public string[] Suffixes = { "", "", "", " II", " IV", " Minor", " Prime", "-7", "-12" };

        [Header("Pools")]
        [Tooltip("Every kind of pool a new planet can roll. Add a Pool Biome asset here to add a world.")]
        public List<BiomeProfile> Biomes = new List<BiomeProfile>();
        [Tooltip("How far a planet's hue may wander from its biome's, either way.")]
        public float HueJitter = 0.06f;

        [Header("Climate")]
        [Tooltip("Seconds a mood lasts on an unstrained planet.")]
        public float MoodLength = 48f;
        [Tooltip("How quickly one mood blends into the next, per second.")]
        public float MoodBlendSpeed = 0.25f;
        [Tooltip("How much full strain shortens each mood.")]
        [Range(0f, 1f)] public float StrainShortening = 0.5f;
        [Tooltip("Chance that a leaning planet's next mood is the one it leans to.")]
        [Range(0f, 1f)] public float LeanChance = 0.35f;

        /// <summary>The biome with this asset name, or null.</summary>
        public BiomeProfile Find(string name)
        {
            foreach (var b in Biomes) if (b != null && b.name == name) return b;
            return null;
        }
    }
}
