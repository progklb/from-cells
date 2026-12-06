using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// How the line finds genes in the tide. Nothing is learned by waiting: genes are things in the world. The
    /// husks of older lines turn up as you cross water you haven't swum before, each holding the next gene in
    /// the order the settings give, and creatures you kill sometimes leave behind a gene they carried. Either
    /// way the gene is only learned when you swim over it and take it.
    /// </summary>
    public sealed class TideDiscovery
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        readonly Lineage _lineage;
        readonly System.Random _rng;
        /// <summary>Squares of ground already crossed, at the scale of the body that crossed them.</summary>
        readonly HashSet<(int x, int z, int scale)> _crossed = new HashSet<(int, int, int)>();
        /// <summary>Genes lying in the world, waiting to be picked up, so no two items offer the same one.</summary>
        readonly HashSet<PartKind> _promised = new HashSet<PartKind>();
        float _explored;

        public TideDiscovery(Lineage lineage, System.Random rng)
        {
            _lineage = lineage;
            _rng = rng;
        }

        /// <summary>Body lengths of new water crossed since the last husk was found.</summary>
        public float Explored => _explored;

        /// <summary>Enough new water has been crossed for another husk to turn up.</summary>
        public bool HuskDue => _explored >= Tuning.HuskEvery && NextHusk(false).HasValue;

        /// <summary>Notes where the body is. Only water it hasn't crossed before, at its current size, counts.</summary>
        public void Travel(Vector3 at, float length)
        {
            float cell = Mathf.Max(0.01f, Tuning.NewGround * length);
            int scale = Mathf.RoundToInt(Mathf.Log(cell) * 4f);
            var key = (Mathf.FloorToInt(at.x / cell), Mathf.FloorToInt(at.z / cell), scale);
            if (_crossed.Add(key) && _crossed.Count > 1) _explored += Tuning.NewGround;
        }

        /// <summary>
        /// The gene the next husk should hold: the first in the settings' order that the line doesn't know and
        /// that no other item already offers. Pass true to set it aside for a husk being placed now.
        /// </summary>
        public PartKind? NextHusk(bool place = true)
        {
            foreach (var kind in Tuning.HuskGenes)
            {
                if (_lineage.Knows(kind) || _promised.Contains(kind)) continue;
                if (place)
                {
                    _promised.Add(kind);
                    _explored = 0f;
                }
                return kind;
            }
            return null;
        }

        /// <summary>
        /// What a killed creature leaves behind, if anything: one of the genes it carried that the line doesn't
        /// know. With <paramref name="anyIfNone"/> it leaves some other unknown gene when its own are all known.
        /// </summary>
        public PartKind? DropFrom(Genome carrier, float chance, bool anyIfNone)
        {
            if (_rng.NextDouble() >= chance) return null;
            var options = new List<PartKind>();
            if (carrier != null)
                foreach (var p in carrier.Parts)
                    if (Offerable(p.Kind) && !options.Contains(p.Kind)) options.Add(p.Kind);
            if (options.Count == 0 && anyIfNone)
                foreach (var kind in PartCatalog.All)
                    if (Offerable(kind)) options.Add(kind);
            if (options.Count == 0) return null;
            var pick = options[_rng.Next(options.Count)];
            _promised.Add(pick);
            return pick;
        }

        /// <summary>Takes a gene that was lying in the world. Returns true if the line didn't know it.</summary>
        public bool Collect(PartKind kind)
        {
            _promised.Remove(kind);
            if (_lineage.Knows(kind)) return false;
            _lineage.Discover(kind);
            return true;
        }

        /// <summary>A gene left lying in the world dissolved or was left far behind, so it can turn up again.</summary>
        public void Release(PartKind kind) => _promised.Remove(kind);

        bool Offerable(PartKind kind) => !_lineage.Knows(kind) && !_promised.Contains(kind);
    }
}
