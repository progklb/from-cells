using System.Collections.Generic;
using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// Every gene family: its prices in the pool and on land, its names in each stage, the clue to finding
    /// it, and what it does to the body. Read through <see cref="PartCatalog"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Gene Catalog", fileName = "GeneCatalog")]
    public sealed class GeneCatalog : SettingsAsset<GeneCatalog>
    {
        [Tooltip("What a newly hatched line can already build.")]
        public PartKind[] Innate = { PartKind.Filter, PartKind.Flagellum };

        [Header("Body shape (land editor)")]
        [Tooltip("Shortest and longest a body can be, relative to its starting length.")]
        public float MinLength = 0.9f, MaxLength = 2.2f;
        [Tooltip("Thinnest and thickest a body can be at any point along it.")]
        public float MinGirth = 0.35f, MaxGirth = 1.6f;
        [Tooltip("How much one Elongate or Shorten click changes the length...")]
        public float LengthStep = 0.15f;
        [Tooltip("...and one Thicken or Thin click the girth.")]
        public float GirthStep = 0.1f;
        [Tooltip("Biomass each reshaping step costs on land.")]
        public int ReshapeCost = 2;

        [Tooltip("One entry per gene family.")]
        public List<PartInfo> Genes = new List<PartInfo>
        {
            new PartInfo { Kind = PartKind.Filter, Cost = 10, PoolCost = new NutrientBag(3), CellName = "Filter Mouth", CreatureName = "Grazing Snout", Blurb = "Eats plants.", TideBlurb = "Draws in drifting motes as you pass. Every extra mouth sweeps a wider path.", Clue = "Known from the start.", Mods = new Traits { EatsPlants = true } },
            new PartInfo { Kind = PartKind.Jaw, Cost = 20, PoolCost = new NutrientBag(5, 0, 2), CellName = "Mandibles", CreatureName = "Jaws", Blurb = "Eats meat. Bites hard. Makes enemies.", TideBlurb = "Eat other creatures, and snap at them with the right mouse button.", Clue = "Watch something larger feed.", Mods = new Traits { Bite = 10, EatsMeat = true } },
            new PartInfo { Kind = PartKind.Flagellum, Cost = 15, PoolCost = new NutrientBag(5), CellName = "Flagellum", CreatureName = "Tail", Blurb = "Raw speed. On land: balance.", TideBlurb = "Speed in the water.", Clue = "Known from the start.", Mods = new Traits { Speed = 0.3f } },
            new PartInfo { Kind = PartKind.Cilia, Cost = 10, PoolCost = new NutrientBag(4), Paired = true, CellName = "Cilia Row", CreatureName = "Leg Pair", Blurb = "Nimble in water. On land these become legs.", TideBlurb = "A little speed. On a body big enough, each row is a pair of legs: four legs take you ashore.", Clue = "Grow larger.", Mods = new Traits { Speed = 0.12f } },
            new PartInfo { Kind = PartKind.Spike, Cost = 15, PoolCost = new NutrientBag(0, 3, 2), Paired = true, CellName = "Spine", CreatureName = "Horn", Blurb = "Damages whatever it touches. Hits harder in a dash.", TideBlurb = "Wounds whatever bites you, and turns a dash into a ram.", Clue = "The line remembers what wounds it.", Mods = new Traits { Thorns = 7 } },
            new PartInfo { Kind = PartKind.Eyespot, Cost = 10, PoolCost = new NutrientBag(1, 0, 0, 3), Paired = true, CellName = "Ocellus", CreatureName = "Eye", Blurb = "Widens your field of view.", TideBlurb = "Lets you see the water around you. Without eyes you sense only what is close.", Clue = "Absorb lumen from the glowing drifters.", Mods = new Traits { Sight = 0.2f } },
            new PartInfo { Kind = PartKind.Toxin, Cost = 25, PoolCost = new NutrientBag(0, 4, 0, 2), CellName = "Toxin Gland", CreatureName = "Venom Gland", Blurb = "Leaves a damaging cloud when you dash.", TideBlurb = "Leaves a cloud of venom behind you when you dash.", Clue = "Survive a sting.", Mods = new Traits { Venom = 6 } },
            new PartInfo { Kind = PartKind.Shell, Cost = 20, PoolCost = new NutrientBag(0, 0, 5), Paired = true, CellName = "Carapace", CreatureName = "Armor Plate", Blurb = "Absorbs hits. Resists Scorch.", TideBlurb = "Takes the edge off every bite and off the scorch, and keeps you wet out of the water.", Clue = "Absorb minerals from rock and ice.", Mods = new Traits { Armor = 0.12f, HeatGuard = 0.5f, Speed = -0.04f } },
            new PartInfo { Kind = PartKind.Fuzz, Cost = 15, PoolCost = new NutrientBag(2, 2), Paired = true, CellName = "Insulation", CreatureName = "Fur", Blurb = "Resists Frost.", TideBlurb = "Holds off the frost.", Clue = "Endure the frost.", Mods = new Traits { FrostGuard = 0.5f, Charm = 0.05f } },
            new PartInfo { Kind = PartKind.Lure, Cost = 20, PoolCost = new NutrientBag(0, 0, 0, 5), CellName = "Photophore", CreatureName = "Display Crest", Blurb = "Signals peaceful intent. Eases alliances.", TideBlurb = "A soft glow that puts other creatures at ease. Hunters take longer to notice you.", Clue = "Earn a species' trust.", Mods = new Traits { Charm = 0.35f } },
            new PartInfo { Kind = PartKind.Jet, Cost = 15, PoolCost = new NutrientBag(3, 0, 2), CellName = "Contractile Jet", CreatureName = "Spiracle", Blurb = "Dash with Shift: ram, or escape. On land: a little speed.", TideBlurb = "Dash with Space: escape, or ram.", Clue = "Learned in a moment of pain.", Mods = new Traits { Jets = 1f, Speed = 0.04f } },
        };

        Dictionary<PartKind, PartInfo> _byKind;

        public PartInfo Get(PartKind kind)
        {
            if (_byKind == null || _byKind.Count != Genes.Count)
            {
                _byKind = new Dictionary<PartKind, PartInfo>();
                foreach (var g in Genes) _byKind[g.Kind] = g;
            }
            return _byKind.TryGetValue(kind, out var info) ? info : null;
        }

        // Inspector edits replace entries, so the lookup is rebuilt after any change.
        void OnValidate() => _byKind = null;
    }
}
