using System;
using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// Lays out the pool procedurally, chunk by chunk around the camera. Which formations appear
    /// depends on the planet's pool biome and on the size tier, so the pool changes as you grow and
    /// differs from world to world. A chunk is generated from its own seed, so it looks the same if
    /// you swim back to it. New chunks never appear on screen: features from an earlier tier stay
    /// where they were, now small, and the new tier's layout grows in beyond the edges of the view.
    /// </summary>
    public sealed class PoolTerrain
    {
        const float ChunkSize = 32f;


        readonly PoolWorld _world;
        readonly int _seed;
        readonly PoolBiome _biome;
        readonly Dictionary<(int tier, int x, int y), List<PoolFeature>> _chunks = new Dictionary<(int, int, int), List<PoolFeature>>();
        readonly List<(int, int, int)> _drop = new List<(int, int, int)>();

        /// <summary>Raised for every husk generated, so the stage can listen for touches.</summary>
        public event Action<AncestralHusk> HuskPlaced;
        /// <summary>The area kept clear around the hatching site.</summary>
        public Vector2 Sanctuary { get; set; }
        public float SanctuaryRadius { get; set; } = 12f;

        public PoolTerrain(PoolWorld world, int seed, PoolBiome biome)
        {
            _world = world;
            _seed = seed;
            _biome = biome;
        }

        /// <summary>Generates chunks near the view and drops far ones. `view` is the half-extent of the camera.</summary>
        public void Update(Vector2 center, Vector2 view, int tier, float scale, bool allowOnScreen)
        {
            float size = ChunkSize * scale;
            // Generate within a ring a little wider than the view; keep until a bit beyond that,
            // so chunks at the edge don't flicker in and out.
            float reach = view.magnitude + size * 0.9f;
            float keep = reach + size * 0.9f;
            int span = Mathf.CeilToInt(reach / size) + 1;
            int cx = Mathf.FloorToInt(center.x / size), cy = Mathf.FloorToInt(center.y / size);
            var visible = new Rect(center - view, view * 2f);
            for (int y = cy - span; y <= cy + span; y++)
            for (int x = cx - span; x <= cx + span; x++)
            {
                var key = (tier, x, y);
                if (_chunks.ContainsKey(key)) continue;
                var rect = new Rect(x * size, y * size, size, size);
                if ((rect.center - center).magnitude > reach) continue;
                if (!allowOnScreen && rect.Overlaps(visible)) continue;
                _chunks[key] = Generate(key, rect, tier, scale);
            }

            // Drop chunks well outside the view, whatever tier made them.
            _drop.Clear();
            foreach (var kv in _chunks)
            {
                var (t, x, y) = kv.Key;
                float s = ChunkSize * PoolGrowth.Tiers[t].Scale;
                Vector2 c = new Vector2((x + 0.5f) * s, (y + 0.5f) * s);
                if ((c - center).magnitude > Mathf.Max(keep, view.magnitude + s * 1.8f)) _drop.Add(kv.Key);
            }
            foreach (var key in _drop)
            {
                foreach (var f in _chunks[key]) if (f != null) f.Retire();
                _chunks.Remove(key);
            }
        }

        List<PoolFeature> Generate((int tier, int x, int y) key, Rect rect, int tier, float scale)
        {
            int hash = Hash(_seed, key.tier, key.x, key.y);
            var rng = new System.Random(hash);
            var made = new List<PoolFeature>();
            var odds = OddsFor(tier);

            void Try(float chance, Func<Vector2, PoolFeature> make, float margin = 0.2f)
            {
                while (chance > 0f)
                {
                    if (rng.NextDouble() < chance)
                    {
                        Vector2 at = new Vector2(
                            Mathf.Lerp(rect.xMin + rect.width * margin, rect.xMax - rect.width * margin, (float)rng.NextDouble()),
                            Mathf.Lerp(rect.yMin + rect.height * margin, rect.yMax - rect.height * margin, (float)rng.NextDouble()));
                        if ((at - Sanctuary).magnitude < SanctuaryRadius * scale) { chance -= 1f; continue; }
                        if (_world.IsBlocked(at, 4f * scale)) { chance -= 1f; continue; }
                        var f = make(at);
                        if (f != null) made.Add(f);
                    }
                    chance -= 1f;
                }
            }

            System.Random Sub() => new System.Random(rng.Next());

            // Currents come first, so formations can be placed in or around them.
            Try(odds.Current, at => PoolFeature.Create<CurrentBand>(_world, at, scale, Sub()), 0.5f);
            Try(odds.Eddy, at => PoolFeature.Create<Eddy>(_world, at, scale, Sub()), 0.4f);
            Try(odds.Rock, at => PoolFeature.Create<RockCluster>(_world, at, scale, Sub()));
            Try(odds.Ice, at => PoolFeature.Create<IceSpire>(_world, at, scale, Sub()));
            Try(odds.Vent, at => PoolFeature.Create<ThermalVent>(_world, at, scale, Sub()));
            Try(odds.Kelp, at => PoolFeature.Create<KelpStand>(_world, at, scale, Sub()));
            Try(odds.Algae, at => PoolFeature.Create<AlgaeMat>(_world, at, scale, Sub()));
            Try(odds.Husk, at =>
            {
                if (_world.Session.Lineage.KnowsEverything) return null;
                var h = PoolFeature.Create<AncestralHusk>(_world, at, scale, Sub());
                HuskPlaced?.Invoke(h);
                return h;
            });
            Try(odds.Jelly, at =>
            {
                _world.Add(StingerJelly.Spawn(_world.Root, at, scale, _world.Session.Planet.Tint));
                return null;
            });
            Try(odds.Lumen, at => PoolFeature.Create<PlanktonSwarm>(_world, at, scale, Sub()));
            Try(odds.Shoal, at => PoolFeature.Create<Shoal>(_world, at, scale, Sub()));
            return made;
        }

        struct Odds
        {
            public float Rock, Ice, Kelp, Algae, Vent, Current, Eddy, Husk, Jelly, Lumen, Shoal;
        }

        /// <summary>Expected count of each feature per chunk, by tier and planet.</summary>
        Odds OddsFor(int tier)
        {
            var o = new Odds
            {
                Rock = 0.55f + tier * 0.15f,
                Ice = tier >= 1 ? 0.15f : 0f,
                Kelp = tier >= 1 ? (tier == 2 ? 1.3f : 0.3f + tier * 0.15f) : 0f,
                Algae = 0.8f - tier * 0.12f,
                Vent = tier >= 3 ? 0.35f : 0f,
                Current = tier >= 1 ? 0.25f + tier * 0.08f : 0f,
                Eddy = tier >= 2 ? 0.12f : 0f,
                Husk = 0.07f + tier * 0.02f,
                Jelly = tier >= 2 ? 0.25f + (tier - 2) * 0.25f : 0f,
                Lumen = tier >= 1 ? 0.5f : 0.12f,
                Shoal = tier >= 2 ? 0.35f + (tier - 2) * 0.3f : 0f,
            };
            switch (_biome)
            {
                case PoolBiome.Glacial: o.Ice = 0.35f + tier * 0.2f; o.Rock *= 0.6f; break;
                case PoolBiome.Kelp: o.Kelp = 0.35f + tier * 0.3f; o.Algae += 0.3f; o.Lumen += 0.3f; break;
                case PoolBiome.Vent: if (tier >= 2) o.Vent = 0.3f + (tier - 2) * 0.25f; o.Rock += 0.2f; break;
                default: o.Rock += 0.35f; if (tier >= 1) o.Current += 0.25f; if (tier >= 2) o.Eddy += 0.1f; break;
            }
            return o;
        }

        static int Hash(int seed, int a, int b, int c)
        {
            unchecked
            {
                int h = seed * 73856093;
                h ^= a * 19349663;
                h ^= b * 83492791;
                h ^= c * 1640531527;
                h ^= h >> 13;
                return h * 1274126177;
            }
        }
    }
}
