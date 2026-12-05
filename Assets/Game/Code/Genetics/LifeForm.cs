using UnityEngine;

namespace LongMemory
{
    /// <summary>Where a form can live.</summary>
    public enum Habitat { Water, Amphibious }

    /// <summary>
    /// One body plan for the life of the tide, as an asset: how big it is, how it moves and how it is built.
    /// The creatures around the player wear whichever of <see cref="JourneySettings.Bodies"/> is nearest their
    /// size, so the pool is always full of things smaller, equal and larger. A new body needs no code.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Life Form", fileName = "LifeForm")]
    public sealed class LifeForm : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("The body's name, for the designer.")]
        public string Title = "Protocell";
        [Tooltip("A note on what this body is, for the designer.")]
        [TextArea(2, 4)] public string Blurb = "Everything smaller than you is food. Everything bigger is weather.";

        [Header("Size and pace")]
        [Tooltip("Typical body length in metres. Creatures wear the body whose size is nearest their own.")]
        public float Size = 0.3f;
        [Tooltip("Top speed, in body lengths per second.")]
        public float Speed = 3.5f;
        [Tooltip("Seconds to reach most of top speed from rest.")]
        public float Acceleration = 0.3f;
        [Tooltip("Turning speed, in degrees per second.")]
        public float TurnRate = 540f;
        [Tooltip("How many bites it can take before it dies.")]
        public float Vigor = 3f;

        [Header("Where it lives")]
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
    }
}
