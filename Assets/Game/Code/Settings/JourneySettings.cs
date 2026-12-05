using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace LongMemory
{
    /// <summary>
    /// The tide: the one continuous chapter in which a cell grows into a shore-walker under a single
    /// isometric camera. Its sizes and what they cost, the camera, feeding, what each gene does there, how
    /// genes are discovered, the life around you, the ground, and the land.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Journey Settings", fileName = "JourneySettings")]
    public sealed class JourneySettings : SettingsAsset<JourneySettings>
    {
        [Header("Flow")]
        [Tooltip("Play the tide (one continuous chapter, isometric throughout) instead of the separate pool, shore and fire chapters.")]
        public bool Enabled = true;

        [Header("Sizes")]
        [Tooltip("The sizes the player can grow through, smallest first. Growing is bought in the genome editor.")]
        public List<SizeClass> Sizes = new List<SizeClass>
        {
            new SizeClass { Title = "Protocell", Epithet = "A membrane with an appetite", Size = 0.3f, GeneRoom = 4, Segments = 1,
                Blurb = "A speck in a warm pool. Everything smaller than you is food; everything bigger is weather." },
            new SizeClass { Title = "Plankton", Epithet = "Adrift, and hungry", Size = 0.75f, GeneRoom = 6, Segments = 1,
                GrowCost = new NutrientBag(8, 0, 2, 2),
                Blurb = "Big enough to be noticed. The motes are smaller now, and so are you, to the things that hunt." },
            new SizeClass { Title = "Krill", Epithet = "A body in sections", Size = 1.9f, GeneRoom = 8, Segments = 5, Jointed = true,
                GrowCost = new NutrientBag(10, 4, 3),
                Blurb = "Jointed now. Cilia grow as legs, mandibles as claws, and a tail whip opens into a fan." },
            new SizeClass { Title = "Shrimp", Epithet = "Armour, and a reason to use it", Size = 4.5f, GeneRoom = 11, Segments = 6, Jointed = true, CanLeaveWater = true,
                GrowCost = new NutrientBag(12, 8, 5),
                Blurb = "Heavy enough to stand. With legs enough under you, the shallows lead up onto the sand." },
            new SizeClass { Title = "Crawler", Epithet = "Lungs, of a kind", Size = 11f, GeneRoom = 14, Segments = 7, Jointed = true, CanLeaveWater = true,
                GrowCost = new NutrientBag(14, 12, 8, 4),
                Blurb = "The largest thing in the pool. The beach is open, and the dunes beyond it." },
        };

        [Header("Bodies of the wild")]
        [Tooltip("Body plans for the creatures around you. Each creature wears the one nearest its size.")]
        [FormerlySerializedAs("Forms")]
        public List<LifeForm> Bodies = new List<LifeForm>();

        [Header("Camera")]
        [Tooltip("How far the camera looks down, in degrees. 35 is classic isometric.")]
        [Range(20f, 70f)] public float Pitch = 35f;
        [Tooltip("The camera's compass heading, in degrees. 45 puts the shore at the top of the screen.")]
        public float Yaw = 45f;
        [Tooltip("Half the height of the view, in body lengths. Larger shows more of the world around you.")]
        public float ViewInBodies = 5.5f;
        [Tooltip("How quickly the view follows a change of size. Higher is snappier.")]
        public float ZoomStiffness = 14f;
        [Tooltip("How far ahead of you the camera leads, in seconds of travel.")]
        public float Lookahead = 0.35f;
        [Tooltip("The mouse wheel can zoom between these multiples of the natural view.")]
        public Vector2 ZoomRange = new Vector2(0.6f, 1.6f);
        [Tooltip("Half the height of the view in the genome editor, in body lengths.")]
        public float EditorView = 0.9f;

        [Header("Feeding")]
        [Tooltip("You can swallow anything up to this fraction of your length just by touching it.")]
        [Range(0.2f, 1f)] public float EatRatio = 0.72f;
        [Tooltip("Anything this many times your length will hunt you.")]
        public float ThreatRatio = 1.45f;
        [Tooltip("A jaw snap can kill anything up to this multiple of your length.")]
        public float SnapRatio = 1.5f;
        [Tooltip("Share of motes that glow with lumen rather than holding sugar.")]
        [Range(0f, 1f)] public float LumenShare = 0.2f;
        [Tooltip("Share of motes that are mineral grit. Any mouth can take grit.")]
        [Range(0f, 1f)] public float GritShare = 0.2f;
        [Tooltip("Protein from eating a creature half your length. Bigger meals give more.")]
        public float MealProtein = 2f;
        [Tooltip("Chance that eating a creature teaches the line one part of its species' body.")]
        [Range(0f, 1f)] public float RemainsInsight = 0.3f;

        [Header("Vitals")]
        [Tooltip("How many bites a body can take before it is torn apart, at full vigor and with no armour.")]
        public float Toughness = 3f;
        [Tooltip("Vigor lost to one bite.")]
        public float BiteDamage = 1f;
        [Tooltip("Seconds between bites from the same hunter.")]
        public float BiteCooldown = 1.1f;
        [Tooltip("Seconds you cannot be bitten again after a bite.")]
        public float Mercy = 1.2f;
        [Tooltip("Vigor regained per second, as a share of the full bar.")]
        public float Regeneration = 0.03f;
        [Tooltip("Vigor regained per second in the middle of a sunbeam, as a share of the full bar.")]
        public float SunbeamMending = 0.25f;
        [Tooltip("Share of held nutrients lost when you are torn apart.")]
        [Range(0f, 1f)] public float DeathNutrientLoss = 0.25f;
        [Tooltip("Seconds before you pull yourself together again.")]
        public float RespawnDelay = 1.6f;
        [Tooltip("Vigor drained per second by a frost, as a share of the full bar, before fur.")]
        public float FrostDrain = 0.02f;
        [Tooltip("Vigor drained per second by a scorch, as a share of the full bar, before shell.")]
        public float ScorchDrain = 0.02f;

        [Header("Genes at work")]
        [Tooltip("Top speed, in body lengths per second, of a body whose genes add up to a speed of 1.")]
        public float BaseSpeed = 2.6f;
        [Tooltip("Seconds to reach most of top speed from rest.")]
        public float Acceleration = 0.3f;
        [Tooltip("Turning speed, in degrees per second.")]
        public float TurnRate = 420f;
        [Tooltip("Speed on land, as a multiple of speed in water.")]
        public float LandPace = 0.75f;
        [Tooltip("Dash speed, as a multiple of top speed, for one jet. More jets dash a little harder.")]
        public float DashSpeed = 3.2f;
        [Tooltip("Seconds a dash lasts.")]
        public float DashTime = 0.22f;
        [Tooltip("Seconds between dashes.")]
        public float DashCooldown = 1f;
        [Tooltip("How far in front a jaw snap reaches, in body lengths.")]
        public float SnapReach = 1.1f;
        [Tooltip("Seconds between snaps.")]
        public float SnapCooldown = 0.45f;
        [Tooltip("Damage of a snap from one set of jaws, in bites.")]
        public float SnapDamage = 2f;
        [Tooltip("Damage to a biter or a rammed creature from one spine, in bites.")]
        public float SpineDamage = 0.5f;
        [Tooltip("Damage of the venom cloud a dash leaves, from one gland, in bites.")]
        public float VenomDamage = 1.5f;
        [Tooltip("Radius of the venom cloud, in body lengths.")]
        public float VenomRadius = 1.4f;
        [Tooltip("Extra view for each pair of eyes, as a share of the normal view.")]
        public float SightView = 0.2f;
        [Tooltip("How much a lure dims a hunter's notice of you, per unit of charm, 0 to 1.")]
        public float CharmStealth = 0.6f;
        [Tooltip("Legs needed to walk out of the water. Every cilia row on a big enough body is a pair of legs.")]
        public int LegsToWalk = 4;

        [Header("Discovery")]
        [Tooltip("Bites survived before the line learns spines.")]
        public int BitesToLearnSpines = 3;
        [Tooltip("Surviving a bite with this little vigor left teaches the toxin gland, 0 to 1.")]
        [Range(0f, 1f)] public float CloseCall = 0.3f;
        [Tooltip("Grit eaten before the line learns to build a shell.")]
        public int GritToLearnShell = 6;
        [Tooltip("Seconds endured in a hard frost before the line learns fur.")]
        public float FrostToLearnFur = 10f;
        [Tooltip("Seconds swimming peaceably beside a creature your size before the line learns the lure.")]
        public float CompanyToLearnLure = 10f;
        [Tooltip("How near a creature must be to count as company, in body lengths.")]
        public float CompanyDistance = 2.5f;
        [Header("Life around you")]
        [Tooltip("Motes of food kept within view.")]
        public int Motes = 34;
        [Tooltip("Creatures smaller than you kept within view.")]
        public int Prey = 7;
        [Tooltip("Creatures about your size kept within view.")]
        public int Peers = 4;
        [Tooltip("Creatures big enough to eat you kept near the view.")]
        public int Hunters = 2;
        [Tooltip("Hunters only appear once you have eaten this many nutrients, so the first moments are calm.")]
        public int HuntersAfter = 20;
        [Tooltip("Hunters kept near the view while you are still the smallest size, before you have built anything to meet them with.")]
        public int FirstSizeHunters = 1;
        [Tooltip("How far creatures notice you, in their body lengths.")]
        public float Sense = 4.5f;
        [Tooltip("Hunters notice you from further away when their species bears a grudge, as a multiple.")]
        public float GrudgeSense = 1.6f;
        [Tooltip("Speed of wildlife as a multiple of their form's speed.")]
        public float WildPace = 0.7f;
        [Tooltip("Things further than this many view heights away are cleared away.")]
        public float ForgetBeyond = 2.4f;

        [Header("World")]
        [Tooltip("Metres up-screen from the start to the waterline.")]
        public float ShoreDistance = 300f;
        [Tooltip("How far the waterline wanders up and down the screen, in metres.")]
        public float CoastWiggle = 45f;
        [Tooltip("Radius of the tidal pool around the start; beyond it the floor drops to the open sea.")]
        public float PoolRadius = 420f;
        [Tooltip("Depth of the pool floor, in metres.")]
        public float PoolDepth = 3f;
        [Tooltip("Height of the bumps on the pool floor, in metres.")]
        public float PoolRelief = 3f;
        [Tooltip("How high the reefs rise off the pool floor, in metres.")]
        public float Reefs = 2.6f;
        [Tooltip("How deep the open sea is beyond the pool, in metres.")]
        public float OpenSeaDepth = 30f;
        [Tooltip("Width of the shelf that rises to the waterline, in metres.")]
        public float ShelfWidth = 50f;
        [Tooltip("Rise of the beach per metre inland.")]
        public float BeachSlope = 0.03f;
        [Tooltip("Width of the flat beach before the dunes, in metres.")]
        public float BeachWidth = 70f;
        [Tooltip("Distance over which the dunes rise, in metres.")]
        public float DuneRise = 170f;
        [Tooltip("Height of the dunes, in metres.")]
        public float DuneHeight = 14f;
        [Tooltip("Height of the ripples on the beach and dunes, in metres.")]
        public float DuneRelief = 5f;
        [Tooltip("Metres inland of the waterline where the eggs are laid.")]
        public float GoalInland = 260f;
        [Tooltip("Number of puddles on the beach and dunes.")]
        public int Puddles = 16;
        [Tooltip("Typical puddle radius, in metres.")]
        public float PuddleRadius = 18f;
        [Tooltip("Number of sunbeams reaching the pool floor.")]
        public int Sunbeams = 36;
        [Tooltip("Sunbeams fall within this distance of the start, in metres.")]
        public float SunbeamField = 140f;
        [Tooltip("Typical sunbeam radius, in metres.")]
        public float SunbeamRadius = 2.4f;
        [Tooltip("How strongly a sunbeam lights the floor and anything standing in it. 1 adds the light's full colour.")]
        public float SunbeamBrightness = 1.3f;
        [Range(0f, 1f)]
        [Tooltip("How much the water clears over the middle of a sunbeam. 0 leaves it as murky as anywhere, 1 makes it glass.")]
        public float SunbeamClearing = 0.6f;
        [Tooltip("Brightness of the rippling lines of focused light inside a sunbeam. 0 turns them off.")]
        public float SunbeamCaustics = 1.2f;

        [Header("Land")]
        [Tooltip("Vigor lost per second out of the water, as a share of the full bar.")]
        public float Drying = 0.03f;
        [Tooltip("Vigor regained per second back in water, as a share of the full bar.")]
        public float Soaking = 0.35f;
        [Tooltip("Seconds between gull dives while you are on land.")]
        public float GullInterval = 7f;
        [Tooltip("Seconds of warning, as the shadow closes in, before a gull strikes.")]
        public float GullWarning = 1.7f;
        [Tooltip("Radius of a gull strike, in body lengths.")]
        public float GullReach = 1.2f;
        [Tooltip("Damage of a gull strike, in bites.")]
        public float GullDamage = 1.5f;
        [Tooltip("Radius around the goal that counts as arriving, in metres.")]
        public float GoalRadius = 30f;

        [Header("Ending")]
        [Tooltip("Seconds the camera spends pulling back over the whole journey.")]
        public float EndingTime = 9f;
        [Tooltip("Half-height of the final view, in metres.")]
        public float EndingView = 260f;
    }
}
