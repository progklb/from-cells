using System.Collections.Generic;

namespace Gloop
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
            [PartKind.Filter] = new PartInfo { Kind = PartKind.Filter, Cost = 10, CellName = "Sieve Mouth", CreatureName = "Grazing Snout", Blurb = "Eats plants. Peaceful, slow, smug.", Mods = new Traits { EatsPlants = true } },
            [PartKind.Jaw] = new PartInfo { Kind = PartKind.Jaw, Cost = 20, CellName = "Snap Jaw", CreatureName = "Big Jaws", Blurb = "Eats meat. Bites hard. Makes enemies.", Mods = new Traits { Bite = 10, EatsMeat = true } },
            [PartKind.Flagellum] = new PartInfo { Kind = PartKind.Flagellum, Cost = 15, CellName = "Whip Tail", CreatureName = "Long Tail", Blurb = "Raw speed. On land: balance and swagger.", Mods = new Traits { Speed = 0.3f } },
            [PartKind.Cilia] = new PartInfo { Kind = PartKind.Cilia, Cost = 10, Paired = true, CellName = "Cilia Row", CreatureName = "Pair of Legs", Blurb = "Nimble in water. On land these BECOME legs.", Mods = new Traits { Speed = 0.12f } },
            [PartKind.Spike] = new PartInfo { Kind = PartKind.Spike, Cost = 15, Paired = true, CellName = "Spike", CreatureName = "Horn", Blurb = "Whoever touches this regrets it.", Mods = new Traits { Thorns = 7 } },
            [PartKind.Eyespot] = new PartInfo { Kind = PartKind.Eyespot, Cost = 10, Paired = true, CellName = "Eyespot", CreatureName = "Googly Eye", Blurb = "See threats sooner. Look surprised always.", Mods = new Traits { Sight = 0.2f } },
            [PartKind.Toxin] = new PartInfo { Kind = PartKind.Toxin, Cost = 25, CellName = "Toxin Sac", CreatureName = "Venom Gland", Blurb = "Leaves a nasty cloud when you dash.", Mods = new Traits { Venom = 6 } },
            [PartKind.Shell] = new PartInfo { Kind = PartKind.Shell, Cost = 20, Paired = true, CellName = "Shell Plate", CreatureName = "Armor Plate", Blurb = "Soaks hits and shrugs off Scorch moods.", Mods = new Traits { Armor = 0.12f, HeatGuard = 0.5f, Speed = -0.04f } },
            [PartKind.Fuzz] = new PartInfo { Kind = PartKind.Fuzz, Cost = 15, Paired = true, CellName = "Warm Fuzz", CreatureName = "Fur Tuft", Blurb = "Keeps you cosy through Frost moods.", Mods = new Traits { FrostGuard = 0.5f, Charm = 0.05f } },
            [PartKind.Lure] = new PartInfo { Kind = PartKind.Lure, Cost = 20, CellName = "Glow Lure", CreatureName = "Glow Crest", Blurb = "Makes friendship easier. Very pretty.", Mods = new Traits { Charm = 0.35f } },
        };

        public static readonly PartKind[] All = (PartKind[])System.Enum.GetValues(typeof(PartKind));
        public static PartInfo Info(PartKind kind) => Table[kind];
    }
}
