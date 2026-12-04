using System.Collections.Generic;
using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The tide: the one continuous chapter in which a cell grows into a shore-walker under a single
    /// isometric camera. Its forms, its camera, who eats whom, the life around you, the ground, and the land.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Journey Settings", fileName = "JourneySettings")]
    public sealed class JourneySettings : SettingsAsset<JourneySettings>
    {
        [Header("Flow")]
        [Tooltip("Play the tide (one continuous chapter, isometric throughout) instead of the separate pool, shore and fire chapters.")]
        public bool Enabled = true;

        [Header("Forms")]
        [Tooltip("The bodies the player wears, in order. The last one walks ashore.")]
        public List<LifeForm> Forms = new List<LifeForm>();
        [Tooltip("Bodies only the wildlife wears: things you never become but will meet.")]
        public List<LifeForm> Wildlife = new List<LifeForm>();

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

        [Header("Who eats whom")]
        [Tooltip("You can swallow anything up to this fraction of your length just by touching it.")]
        [Range(0.2f, 1f)] public float EatRatio = 0.72f;
        [Tooltip("Anything this many times your length will hunt you.")]
        public float ThreatRatio = 1.45f;
        [Tooltip("A claw snap can kill anything up to this multiple of your length.")]
        public float SnapRatio = 1.5f;
        [Tooltip("Growth from a mote of food.")]
        public float MoteGrowth = 1f;
        [Tooltip("Growth from eating a creature half your length. Bigger meals give more.")]
        public float MealGrowth = 4f;

        [Header("Vitals")]
        [Tooltip("Vigor lost to one bite.")]
        public float BiteDamage = 1f;
        [Tooltip("Seconds between bites from the same hunter.")]
        public float BiteCooldown = 1.1f;
        [Tooltip("Seconds you cannot be bitten again after a bite.")]
        public float Mercy = 1.2f;
        [Tooltip("Vigor regained per second, as a share of the full bar.")]
        public float Regeneration = 0.03f;
        [Tooltip("Share of the current form's growth lost when you are torn apart.")]
        [Range(0f, 1f)] public float DeathGrowthLoss = 0.3f;
        [Tooltip("Seconds before you pull yourself together again.")]
        public float RespawnDelay = 1.6f;

        [Header("Knacks")]
        [Tooltip("Dash speed, as a multiple of top speed.")]
        public float DashSpeed = 3.2f;
        [Tooltip("Seconds a dash lasts.")]
        public float DashTime = 0.22f;
        [Tooltip("Seconds between dashes.")]
        public float DashCooldown = 1f;
        [Tooltip("How far in front a claw snap reaches, in body lengths.")]
        public float SnapReach = 1.1f;
        [Tooltip("Seconds between snaps.")]
        public float SnapCooldown = 0.45f;
        [Tooltip("Damage of a snap, in bites.")]
        public float SnapDamage = 2f;
        [Tooltip("Growth per second while basking in a sunbeam, at its centre.")]
        public float BaskGrowth = 1.2f;
        [Tooltip("Vigor regained per second while basking, as a share of the full bar.")]
        public float BaskMending = 0.25f;
        [Tooltip("Damage a hunter takes for biting a spined body, in bites.")]
        public float SpineDamage = 1f;

        [Header("Life around you")]
        [Tooltip("Motes of food kept within view.")]
        public int Motes = 34;
        [Tooltip("Creatures smaller than you kept within view.")]
        public int Prey = 7;
        [Tooltip("Creatures about your size kept within view.")]
        public int Peers = 4;
        [Tooltip("Creatures big enough to eat you kept near the view.")]
        public int Hunters = 2;
        [Tooltip("Hunters only appear once you have this much of the current form's growth, 0 to 1.")]
        [Range(0f, 1f)] public float HuntersFrom = 0.35f;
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
