using System;
using UnityEngine;

namespace LongMemory
{
    /// <summary>The verbs a form adds to the journey. Each form keeps the ones before it.</summary>
    [Flags]
    public enum Knack
    {
        None = 0,
        /// <summary>Standing in a sunbeam feeds and mends.</summary>
        Bask = 1,
        /// <summary>Anything that bites you is pricked and backs off.</summary>
        Spines = 2,
        /// <summary>A short burst of speed on Space.</summary>
        Dash = 4,
        /// <summary>A claw strike in front, on the right mouse button, that can take prey bigger than you.</summary>
        Snap = 8,
        /// <summary>Breathes air, so it can leave the water. It dries out on land.</summary>
        Breathe = 16,
    }

    /// <summary>Where a form can live.</summary>
    public enum Habitat { Water, Amphibious }

    /// <summary>
    /// One body the lineage wears on the long way up from the pool, as an asset: how big it is, how it
    /// moves, what it can do, and how it is built. The player's path is the ordered list in
    /// <see cref="JourneySettings.Forms"/>; the same assets also dress the wildlife, so the creatures around
    /// you are the forms you were and the forms you will become. A new form needs no code.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Life Form", fileName = "LifeForm")]
    public sealed class LifeForm : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("The form's name, shown as the chapter title when you become it.")]
        public string Title = "Protocell";
        [Tooltip("A short line under the title.")]
        public string Epithet = "A membrane with an appetite";
        [Tooltip("A few sentences for the summary panel.")]
        [TextArea(2, 4)] public string Blurb = "Everything smaller than you is food. Everything bigger is weather.";
        [Tooltip("The controls this form adds, shown at the bottom of the screen.")]
        [TextArea(1, 3)] public string Hint = "WASD or hold the left mouse button to swim. Touch anything smaller than you to eat it.";

        [Header("Size and pace")]
        [Tooltip("Body length in metres when you first become this form. The whole view is framed around it.")]
        public float Size = 0.3f;
        [Tooltip("How much longer the body is by the time it is ready to change, as a multiple of Size.")]
        public float GrowsTo = 1.6f;
        [Tooltip("Growth needed to become the next form. A mote of food is worth 1.")]
        public float GrowthNeeded = 30f;
        [Tooltip("Top speed, in body lengths per second.")]
        public float Speed = 3.5f;
        [Tooltip("Seconds to reach most of top speed from rest.")]
        public float Acceleration = 0.3f;
        [Tooltip("Turning speed, in degrees per second.")]
        public float TurnRate = 540f;
        [Tooltip("How many bites it can take before it dies.")]
        public float Vigor = 3f;

        [Header("What it can do")]
        [Tooltip("The verbs this form has. Later forms usually keep the earlier ones.")]
        public Knack Knacks;
        [Tooltip("Water forms cannot leave the water. Amphibious forms can walk on land.")]
        public Habitat Habitat;

        [Header("Body plan: colours")]
        [Tooltip("Main body colour.")]
        public Color Body = new Color(0.55f, 0.72f, 0.66f);
        [Tooltip("Colour of limbs, spines, claws and fins.")]
        public Color Accent = new Color(0.86f, 0.78f, 0.6f);
        [Tooltip("Colour of the glowing spots along the body. Black for none.")]
        public Color Glow = Color.black;

        [Header("Body plan: shape (proportions of body length)")]
        [Tooltip("Width of the widest segment.")]
        public float Width = 0.8f;
        [Tooltip("Height of the widest segment.")]
        public float Height = 0.6f;
        [Tooltip("Number of body segments, head to tail.")]
        [Range(1, 9)] public int Segments = 1;
        [Tooltip("How much narrower the last segment is than the first, 0 to 1.")]
        [Range(0f, 1f)] public float Taper = 0.3f;
        [Tooltip("How far the body sways side to side when swimming, in degrees per segment.")]
        public float Undulation = 8f;

        [Header("Body plan: parts")]
        [Tooltip("Number of beating hairs around the rim.")]
        public int Cilia;
        [Tooltip("Number of rigid spines radiating from the body.")]
        public int Spines;
        [Tooltip("Length of the spines.")]
        public float SpineLength = 0.6f;
        [Tooltip("Pairs of legs or swimmerets under the body.")]
        public int LegPairs;
        [Tooltip("Length of each leg.")]
        public float LegLength = 0.35f;
        [Tooltip("Length of the antennae. Zero for none.")]
        public float AntennaLength;
        [Tooltip("Whether it has a pair of claws at the front.")]
        public bool Claws;
        [Tooltip("Whether it has a fan of fins at the tail.")]
        public bool TailFan;
        [Tooltip("Whether it has eyes, and whether they sit on stalks.")]
        public bool Eyes, EyeStalks;

        /// <summary>Whether this form can go where the ground is above the water.</summary>
        public bool CanWalk => Habitat == Habitat.Amphibious;

        public bool Has(Knack knack) => (Knacks & knack) != 0;
    }
}
