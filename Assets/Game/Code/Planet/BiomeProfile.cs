using System;
using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>The formations and drifting life a pool chunk can contain.</summary>
    public enum PoolFeatureKind { Rock, Ice, Kelp, Algae, Vent, Current, Eddy, Husk, Jelly, Lumen, Shoal }

    /// <summary>
    /// One kind of pool, as an asset: what it is built from, how much it feeds you and with what, how
    /// crowded and dangerous it is, which mood the planet drifts towards, and any rule of its own. A new
    /// world is a new asset added to <see cref="PlanetSettings.Biomes"/>; no code needed.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Pool Biome", fileName = "Biome")]
    public sealed class BiomeProfile : ScriptableObject
    {
        [Header("Identity")]
        [TextArea(2, 4)] public string Blurb = "A pool.";
        [Tooltip("Hue of the planet's colour cast, 0 to 1.")]
        [Range(0f, 1f)] public float Hue = 0.72f;
        [Tooltip("The colour of the pool's crystal spires: ice, salt, glass.")]
        public Color Crystal = new Color(0.62f, 0.8f, 0.9f);
        [Tooltip("Colour closing in from the screen edges; alpha is its strength. Clear for open water.")]
        public Color Haze = Color.clear;

        [Header("Feeding")]
        [Tooltip("Multiplies how much loose food drifts about.")]
        public float Food = 1f;
        [Tooltip("Multiplies the share of loose food that is mineral.")]
        public float Minerals = 1f;
        [Tooltip("Multiplies the share of loose food that is lumen.")]
        public float Lumen = 1f;
        [Tooltip("Share of loose food that drifts in frozen, inedible until a scorch, a vent or a dash frees it.")]
        [Range(0f, 1f)] public float Frozen;

        [Header("Life")]
        [Tooltip("Multiplies how many wild cells share the pool.")]
        public float Crowd = 1f;
        [Tooltip("Multiplies the share of wild cells that hunt.")]
        public float Hunters = 1f;
        [Tooltip("How many grazing species share the planet.")]
        public int Grazers = 3;
        [Tooltip("How many hunting species share the planet.")]
        public int Hunting = 2;
        [Tooltip("Multiplies how far each kill or kindness moves a species' memory of you.")]
        public float Memory = 1f;

        [Header("Hazards")]
        [Tooltip("Vigor per second the water itself takes, before armour.")]
        public float Corrosion;
        [Tooltip("Strain per second added to the planet just by living here.")]
        public float Strain;
        [Tooltip("Multiplies how far you can see.")]
        public float Sight = 1f;

        [Header("Climate")]
        [Tooltip("Whether the planet keeps drifting back to one mood.")]
        public bool Leans;
        public Mood LeansTo = Mood.Mild;

        [Header("Terrain")]
        [Tooltip("Applied in order to the size tier's own odds (see PoolSettings).")]
        public List<TerrainRule> Terrain = new List<TerrainRule>();

        /// <summary>The mood the planet keeps returning to, if any.</summary>
        public Mood? Lean => Leans ? LeansTo : (Mood?)null;

        /// <summary>Reshapes a tier's formation odds for this kind of pool.</summary>
        public void Shape(PoolOdds odds, int tier)
        {
            foreach (var rule in Terrain) rule.Apply(odds, tier);
        }
    }

    /// <summary>
    /// One change to a formation's expected count per chunk, from a given size tier on:
    /// <c>clamp(odds × Scale + Add + PerTier × tier, Floor, Cap)</c>. Scale 0 replaces the tier's value outright.
    /// </summary>
    [Serializable]
    public sealed class TerrainRule
    {
        public PoolFeatureKind Feature;
        [Tooltip("The rule applies from this size tier on (0 is the first).")]
        public int FromTier;
        public float Scale = 1f;
        public float Add;
        public float PerTier;
        public float Floor;
        public float Cap = 99f;

        public void Apply(PoolOdds odds, int tier)
        {
            if (tier < FromTier) return;
            odds[Feature] = Mathf.Clamp(odds[Feature] * Scale + Add + PerTier * tier, Floor, Cap);
        }
    }

    /// <summary>Expected count of each formation per pool chunk.</summary>
    [Serializable]
    public sealed class PoolOdds
    {
        public float Rock, Ice, Kelp, Algae, Vent, Current, Eddy, Husk, Jelly, Lumen, Shoal;

        public PoolOdds Clone() => (PoolOdds)MemberwiseClone();

        public float this[PoolFeatureKind kind]
        {
            get
            {
                switch (kind)
                {
                    case PoolFeatureKind.Rock: return Rock;
                    case PoolFeatureKind.Ice: return Ice;
                    case PoolFeatureKind.Kelp: return Kelp;
                    case PoolFeatureKind.Algae: return Algae;
                    case PoolFeatureKind.Vent: return Vent;
                    case PoolFeatureKind.Current: return Current;
                    case PoolFeatureKind.Eddy: return Eddy;
                    case PoolFeatureKind.Husk: return Husk;
                    case PoolFeatureKind.Jelly: return Jelly;
                    case PoolFeatureKind.Lumen: return Lumen;
                    default: return Shoal;
                }
            }
            set
            {
                switch (kind)
                {
                    case PoolFeatureKind.Rock: Rock = value; break;
                    case PoolFeatureKind.Ice: Ice = value; break;
                    case PoolFeatureKind.Kelp: Kelp = value; break;
                    case PoolFeatureKind.Algae: Algae = value; break;
                    case PoolFeatureKind.Vent: Vent = value; break;
                    case PoolFeatureKind.Current: Current = value; break;
                    case PoolFeatureKind.Eddy: Eddy = value; break;
                    case PoolFeatureKind.Husk: Husk = value; break;
                    case PoolFeatureKind.Jelly: Jelly = value; break;
                    case PoolFeatureKind.Lumen: Lumen = value; break;
                    default: Shoal = value; break;
                }
            }
        }
    }
}
