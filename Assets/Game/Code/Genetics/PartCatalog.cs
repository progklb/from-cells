using System.Collections.Generic;

namespace LongMemory
{
    /// <summary>Static description of a gene family and how it reads in each stage.</summary>
    public sealed class PartInfo
    {
        public PartKind Kind;
        public int Cost;
        public string CellName, CreatureName, Blurb;
        public Traits Mods;
        public bool Paired;
    }

    public static class PartCatalog
    {
        static readonly Dictionary<PartKind, PartInfo> Table = new Dictionary<PartKind, PartInfo>
        {
            [PartKind.Filter] = new PartInfo { Kind = PartKind.Filter, Cost = 10, CellName = "Filter Mouth", CreatureName = "Grazing Snout", Blurb = "Eats plants.", Mods = new Traits { EatsPlants = true } },
            [PartKind.Jaw] = new PartInfo { Kind = PartKind.Jaw, Cost = 20, CellName = "Mandibles", CreatureName = "Jaws", Blurb = "Eats meat. Bites hard. Makes enemies.", Mods = new Traits { Bite = 10, EatsMeat = true } },
            [PartKind.Flagellum] = new PartInfo { Kind = PartKind.Flagellum, Cost = 15, CellName = "Flagellum", CreatureName = "Tail", Blurb = "Raw speed. On land: balance.", Mods = new Traits { Speed = 0.3f } },
            [PartKind.Cilia] = new PartInfo { Kind = PartKind.Cilia, Cost = 10, Paired = true, CellName = "Cilia Row", CreatureName = "Leg Pair", Blurb = "Nimble in water. On land these become legs.", Mods = new Traits { Speed = 0.12f } },
            [PartKind.Spike] = new PartInfo { Kind = PartKind.Spike, Cost = 15, Paired = true, CellName = "Spine", CreatureName = "Horn", Blurb = "Damages whatever it touches.", Mods = new Traits { Thorns = 7 } },
            [PartKind.Eyespot] = new PartInfo { Kind = PartKind.Eyespot, Cost = 10, Paired = true, CellName = "Ocellus", CreatureName = "Eye", Blurb = "Widens your field of view.", Mods = new Traits { Sight = 0.2f } },
            [PartKind.Toxin] = new PartInfo { Kind = PartKind.Toxin, Cost = 25, CellName = "Toxin Gland", CreatureName = "Venom Gland", Blurb = "Leaves a damaging cloud when you dash.", Mods = new Traits { Venom = 6 } },
            [PartKind.Shell] = new PartInfo { Kind = PartKind.Shell, Cost = 20, Paired = true, CellName = "Carapace", CreatureName = "Armor Plate", Blurb = "Absorbs hits. Resists Scorch.", Mods = new Traits { Armor = 0.12f, HeatGuard = 0.5f, Speed = -0.04f } },
            [PartKind.Fuzz] = new PartInfo { Kind = PartKind.Fuzz, Cost = 15, Paired = true, CellName = "Insulation", CreatureName = "Fur", Blurb = "Resists Frost.", Mods = new Traits { FrostGuard = 0.5f, Charm = 0.05f } },
            [PartKind.Lure] = new PartInfo { Kind = PartKind.Lure, Cost = 20, CellName = "Photophore", CreatureName = "Display Crest", Blurb = "Signals peaceful intent. Eases alliances.", Mods = new Traits { Charm = 0.35f } },
        };

        public static readonly PartKind[] All = (PartKind[])System.Enum.GetValues(typeof(PartKind));
        public static PartInfo Info(PartKind kind) => Table[kind];
    }
}
