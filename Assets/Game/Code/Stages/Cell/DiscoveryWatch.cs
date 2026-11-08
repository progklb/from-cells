using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// Decides when the line learns that a part is possible. Nothing is handed out on a timer: each
    /// part has a cause in the world, and eating another species' remains can teach you its anatomy.
    /// </summary>
    public sealed class DiscoveryWatch
    {
        static float RemainsInsight => PoolSettings.Instance.RemainsInsight;
        static float FrostToLearn => PoolSettings.Instance.FrostToLearn;
        static int GritToLearn => PoolSettings.Instance.GritToLearn;

        readonly Lineage _lineage;
        readonly System.Random _rng;
        float _frost;
        int _grit;

        public DiscoveryWatch(Lineage lineage, System.Random rng)
        {
            _lineage = lineage;
            _rng = rng;
        }

        /// <summary>Pain teaches: the first wound of any kind reveals jets; spines and stings reveal themselves.</summary>
        public void Wounded(WoundKind kind)
        {
            _lineage.Discover(PartKind.Jet);
            if (kind == WoundKind.Thorn) _lineage.Discover(PartKind.Spike);
            if (kind == WoundKind.Sting || kind == WoundKind.Toxin) _lineage.Discover(PartKind.Toxin);
        }

        public void Ate(Food food)
        {
            switch (food.Kind)
            {
                case FoodKind.Mineral:
                    if (++_grit >= GritToLearn) _lineage.Discover(PartKind.Shell);
                    break;
                case FoodKind.Lumen:
                    _lineage.Discover(PartKind.Eyespot);
                    break;
                case FoodKind.Meat:
                    if (food.Source != null && _rng.NextDouble() < RemainsInsight) LearnFrom(food.Source.Genome);
                    break;
            }
        }

        /// <summary>Remains are a body plan: learn one part of it you didn't know.</summary>
        void LearnFrom(Genome g)
        {
            var options = new System.Collections.Generic.List<PartKind>();
            foreach (var p in g.Parts) if (!_lineage.Knows(p.Kind) && !options.Contains(p.Kind)) options.Add(p.Kind);
            if (options.Count > 0) _lineage.Discover(options[_rng.Next(options.Count)]);
        }

        /// <summary>Called every frame with how hard the cold is biting.</summary>
        public void Endure(float frostExposure, float dt)
        {
            if (frostExposure < 0.4f) return;
            _frost += dt;
            if (_frost >= FrostToLearn) _lineage.Discover(PartKind.Fuzz);
        }

        public void Befriended() => _lineage.Discover(PartKind.Lure);
        public void Grew(int tier)
        {
            if (tier >= 1) _lineage.Discover(PartKind.Cilia);
        }
        public void Witnessed() => _lineage.Discover(PartKind.Jaw);

        /// <summary>An ancestral husk reveals something at random, preferring parts that are otherwise hard to find.</summary>
        public PartKind? Husk() => _lineage.DiscoverAny(_rng);
    }
}
