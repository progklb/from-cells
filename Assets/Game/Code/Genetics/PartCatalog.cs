using System.Collections.Generic;

namespace LongMemory
{
    /// <summary>Static description of a gene family and how it reads in each stage.</summary>
    public sealed class PartInfo
    {
        public PartKind Kind;
        /// <summary>Price on land, in biomass.</summary>
        public int Cost;
        /// <summary>Price in the pool, where a part is built from particular nutrients.</summary>
        public NutrientBag PoolCost;
        public string CellName, CreatureName, Blurb;
        /// <summary>A clue shown in the pool's editor while the part is still undiscovered.</summary>
        public string Clue;
        public Traits Mods;
        public bool Paired;
    }

    public static class PartCatalog
    {
        static readonly Dictionary<PartKind, PartInfo> Table = new Dictionary<PartKind, PartInfo>
        {
            [PartKind.Filter] = new PartInfo { Kind = PartKind.Filter, Cost = 10, PoolCost = new NutrientBag(3), CellName = "Filter Mouth", CreatureName = "Grazing Snout", Blurb = "Eats plants.", Clue = "Known from the start.", Mods = new Traits { EatsPlants = true } },
            [PartKind.Jaw] = new PartInfo { Kind = PartKind.Jaw, Cost = 20, PoolCost = new NutrientBag(5, 0, 2), CellName = "Mandibles", CreatureName = "Jaws", Blurb = "Eats meat. Bites hard. Makes enemies.", Clue = "Watch something larger feed.", Mods = new Traits { Bite = 10, EatsMeat = true } },
            [PartKind.Flagellum] = new PartInfo { Kind = PartKind.Flagellum, Cost = 15, PoolCost = new NutrientBag(5), CellName = "Flagellum", CreatureName = "Tail", Blurb = "Raw speed. On land: balance.", Clue = "Known from the start.", Mods = new Traits { Speed = 0.3f } },
            [PartKind.Cilia] = new PartInfo { Kind = PartKind.Cilia, Cost = 10, PoolCost = new NutrientBag(4), Paired = true, CellName = "Cilia Row", CreatureName = "Leg Pair", Blurb = "Nimble in water. On land these become legs.", Clue = "Grow larger.", Mods = new Traits { Speed = 0.12f } },
            [PartKind.Spike] = new PartInfo { Kind = PartKind.Spike, Cost = 15, PoolCost = new NutrientBag(0, 3, 2), Paired = true, CellName = "Spine", CreatureName = "Horn", Blurb = "Damages whatever it touches. Hits harder in a dash.", Clue = "The line remembers what wounds it.", Mods = new Traits { Thorns = 7 } },
            [PartKind.Eyespot] = new PartInfo { Kind = PartKind.Eyespot, Cost = 10, PoolCost = new NutrientBag(1, 0, 0, 3), Paired = true, CellName = "Ocellus", CreatureName = "Eye", Blurb = "Widens your field of view.", Clue = "Absorb lumen from the glowing drifters.", Mods = new Traits { Sight = 0.2f } },
            [PartKind.Toxin] = new PartInfo { Kind = PartKind.Toxin, Cost = 25, PoolCost = new NutrientBag(0, 4, 0, 2), CellName = "Toxin Gland", CreatureName = "Venom Gland", Blurb = "Leaves a damaging cloud when you dash.", Clue = "Survive a sting.", Mods = new Traits { Venom = 6 } },
            [PartKind.Shell] = new PartInfo { Kind = PartKind.Shell, Cost = 20, PoolCost = new NutrientBag(0, 0, 5), Paired = true, CellName = "Carapace", CreatureName = "Armor Plate", Blurb = "Absorbs hits. Resists Scorch.", Clue = "Absorb minerals from rock and ice.", Mods = new Traits { Armor = 0.12f, HeatGuard = 0.5f, Speed = -0.04f } },
            [PartKind.Fuzz] = new PartInfo { Kind = PartKind.Fuzz, Cost = 15, PoolCost = new NutrientBag(2, 2), Paired = true, CellName = "Insulation", CreatureName = "Fur", Blurb = "Resists Frost.", Clue = "Endure the frost.", Mods = new Traits { FrostGuard = 0.5f, Charm = 0.05f } },
            [PartKind.Lure] = new PartInfo { Kind = PartKind.Lure, Cost = 20, PoolCost = new NutrientBag(0, 0, 0, 5), CellName = "Photophore", CreatureName = "Display Crest", Blurb = "Signals peaceful intent. Eases alliances.", Clue = "Earn a species' trust.", Mods = new Traits { Charm = 0.35f } },
            [PartKind.Jet] = new PartInfo { Kind = PartKind.Jet, Cost = 15, PoolCost = new NutrientBag(3, 0, 2), CellName = "Contractile Jet", CreatureName = "Spiracle", Blurb = "Dash with Shift: ram, or escape. On land: a little speed.", Clue = "Learned in a moment of pain.", Mods = new Traits { Jets = 1f, Speed = 0.04f } },
        };

        public static readonly PartKind[] All = (PartKind[])System.Enum.GetValues(typeof(PartKind));
        public static PartInfo Info(PartKind kind) => Table[kind];

        /// <summary>What a newly hatched line can already build.</summary>
        public static readonly PartKind[] Innate = { PartKind.Filter, PartKind.Flagellum };
    }
}
