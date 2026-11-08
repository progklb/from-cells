using System;
using UnityEngine;

namespace LongMemory
{
    /// <summary>The character of a pool: which formations and life dominate it.</summary>
    public enum PoolBiome { Basalt, Glacial, Kelp, Vent, Brine, Bloom, Trench, Tidal }

    /// <summary>
    /// Everything that makes one kind of pool play differently from another: what it is built from,
    /// how much it feeds you and with what, how crowded and how dangerous it is, and which mood the
    /// planet drifts towards. A new world is one more entry in <see cref="All"/>.
    /// </summary>
    public sealed class BiomeProfile
    {
        public PoolBiome Biome;
        public string Blurb;
        /// <summary>Hue of the planet's colour cast, 0..1.</summary>
        public float Hue;
        /// <summary>The colour of the pool's crystal spires: ice, salt, glass.</summary>
        public Color Crystal = new Color(0.62f, 0.8f, 0.9f);

        /// <summary>Multiplies how much loose food drifts about.</summary>
        public float Food = 1f;
        /// <summary>Multiply the share of loose food that is mineral, or lumen.</summary>
        public float Minerals = 1f, Lumen = 1f;
        /// <summary>Multiplies how many wild cells share the pool.</summary>
        public float Crowd = 1f;
        /// <summary>Multiplies the share of wild cells that hunt.</summary>
        public float Hunters = 1f;
        /// <summary>The mood the planet keeps returning to, if any.</summary>
        public Mood? Lean;
        /// <summary>Adjusts the expected count of each formation per chunk, given the size tier.</summary>
        public Action<PoolOdds, int> Terrain = (o, tier) => { };

        public static readonly BiomeProfile[] All =
        {
            new BiomeProfile
            {
                Biome = PoolBiome.Basalt, Hue = 0.72f,
                Blurb = "Basalt pool. Broken rock, strong currents.",
                Terrain = (o, tier) => { o.Rock += 0.35f; if (tier >= 1) o.Current += 0.25f; if (tier >= 2) o.Eddy += 0.1f; },
            },
            new BiomeProfile
            {
                Biome = PoolBiome.Glacial, Hue = 0.55f, Lean = Mood.Frost,
                Blurb = "Glacial pool. Ice formations, cold water, minerals locked in crystal.",
                Terrain = (o, tier) => { o.Ice = 0.35f + tier * 0.2f; o.Rock *= 0.6f; },
            },
            new BiomeProfile
            {
                Biome = PoolBiome.Kelp, Hue = 0.36f, Lean = Mood.Bloom,
                Blurb = "Kelp pool. Dense plant life and drifting light.",
                Terrain = (o, tier) => { o.Kelp = 0.35f + tier * 0.3f; o.Algae += 0.3f; o.Lumen += 0.3f; },
            },
            new BiomeProfile
            {
                Biome = PoolBiome.Vent, Hue = 0.05f, Lean = Mood.Scorch,
                Blurb = "Vent pool. Hot springs in the dark, rich in minerals.",
                Terrain = (o, tier) => { if (tier >= 2) o.Vent = 0.3f + (tier - 2) * 0.25f; o.Rock += 0.2f; },
            },
            new BiomeProfile
            {
                // Rich in building material, poor in meals: you can afford parts but not the time to grow.
                Biome = PoolBiome.Brine, Hue = 0.93f, Lean = Mood.Scorch,
                Crystal = new Color(0.92f, 0.78f, 0.8f),
                Food = 0.55f, Minerals = 3f, Lumen = 0.6f, Crowd = 0.7f, Hunters = 0.8f,
                Blurb = "Brine pool. Salt towers and thin pickings; every other mouthful is mineral.",
                Terrain = (o, tier) => { o.Ice = 0.3f + tier * 0.25f; o.Algae *= 0.5f; o.Kelp *= 0.3f; },
            },
            new BiomeProfile
            {
                // Plenty for everyone, so everyone is here: food is easy, room to move is not.
                Biome = PoolBiome.Bloom, Hue = 0.46f, Lean = Mood.Bloom,
                Food = 1.35f, Lumen = 2.5f, Crowd = 1.35f, Hunters = 0.9f,
                Blurb = "Bloom pool. A plankton boom; light everywhere, and every cell for miles has come to eat it.",
                Terrain = (o, tier) => { o.Lumen += 1f; o.Algae += 0.6f; if (tier >= 1) o.Jelly = Mathf.Max(o.Jelly, 0.2f) * 1.5f; },
            },
            new BiomeProfile
            {
                // Little grows and much hunts; the vents come early and are the only warm table.
                Biome = PoolBiome.Trench, Hue = 0.64f, Lean = Mood.Frost,
                Crystal = new Color(0.5f, 0.55f, 0.85f),
                Food = 0.7f, Minerals = 1.6f, Lumen = 1.5f, Crowd = 0.9f, Hunters = 1.5f,
                Blurb = "Trench pool. Cold and deep. Little grows, much hunts, and the vents keep the dark alive.",
                Terrain = (o, tier) => { if (tier >= 1) o.Vent = 0.25f + tier * 0.12f; o.Algae *= 0.4f; o.Kelp *= 0.3f; o.Lumen += 0.3f; o.Rock += 0.2f; },
            },
            new BiomeProfile
            {
                // The water does the swimming: currents everywhere from the first moment, carrying food in.
                Biome = PoolBiome.Tidal, Hue = 0.15f,
                Food = 1.1f,
                Blurb = "Tidal pool. The water never rests; it carries food, and you, wherever it pleases.",
                Terrain = (o, tier) => { o.Current = 0.5f + tier * 0.12f; o.Eddy = tier >= 1 ? 0.25f : 0.1f; o.Rock += 0.15f; o.Algae += 0.2f; },
            },
        };

        public static BiomeProfile Of(PoolBiome biome)
        {
            foreach (var p in All) if (p.Biome == biome) return p;
            return All[0];
        }
    }

    /// <summary>Expected count of each formation per pool chunk.</summary>
    public sealed class PoolOdds
    {
        public float Rock, Ice, Kelp, Algae, Vent, Current, Eddy, Husk, Jelly, Lumen, Shoal;
    }
}
