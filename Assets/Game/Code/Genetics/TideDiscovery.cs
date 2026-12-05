using System.Collections.Generic;

namespace LongMemory
{
    /// <summary>
    /// How the line learns, in the tide, that a part is possible. As in the pool, nothing is handed out on a
    /// timer: pain teaches jets, repeated wounds teach spines, lumen teaches eyes, grit teaches shells,
    /// watching a hunter feed teaches jaws, and eating another species can teach its anatomy.
    /// </summary>
    public sealed class TideDiscovery
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        readonly Lineage _lineage;
        readonly System.Random _rng;
        int _bites, _grit;
        float _frost, _company;

        public TideDiscovery(Lineage lineage, System.Random rng)
        {
            _lineage = lineage;
            _rng = rng;
        }

        /// <summary>A wound. The first teaches the line to bolt; enough of them teach it to bristle.</summary>
        public void Bitten(float vigorLeft)
        {
            _lineage.Discover(PartKind.Jet);
            if (++_bites >= Tuning.BitesToLearnSpines) _lineage.Discover(PartKind.Spike);
            if (vigorLeft > 0f && vigorLeft <= Tuning.CloseCall) _lineage.Discover(PartKind.Toxin);
        }

        public void Ate(Nutrient n)
        {
            if (n == Nutrient.Lumen) _lineage.Discover(PartKind.Eyespot);
            if (n == Nutrient.Mineral && ++_grit >= Tuning.GritToLearnShell) _lineage.Discover(PartKind.Shell);
        }

        /// <summary>A hunter fed within sight.</summary>
        public void Witnessed() => _lineage.Discover(PartKind.Jaw);

        public void Grew() => _lineage.Discover(PartKind.Cilia);

        /// <summary>Remains are a body plan: sometimes they teach one part of it the line didn't know.</summary>
        public PartKind? AteRemains(Genome g)
        {
            if (g == null || _rng.NextDouble() >= Tuning.RemainsInsight) return null;
            var options = new List<PartKind>();
            foreach (var p in g.Parts) if (!_lineage.Knows(p.Kind) && !options.Contains(p.Kind)) options.Add(p.Kind);
            if (options.Count == 0) return null;
            var pick = options[_rng.Next(options.Count)];
            _lineage.Discover(pick);
            return pick;
        }

        /// <summary>Called each frame with how hard the frost is biting, 0 to 1.</summary>
        public void Endure(float frost, float dt)
        {
            if (frost < 0.5f) return;
            _frost += dt;
            if (_frost >= Tuning.FrostToLearnFur) _lineage.Discover(PartKind.Fuzz);
        }

        /// <summary>Called each frame while swimming peaceably beside a creature of your own size.</summary>
        public void KeptCompany(float dt)
        {
            _company += dt;
            if (_company >= Tuning.CompanyToLearnLure) _lineage.Discover(PartKind.Lure);
        }
    }
}
