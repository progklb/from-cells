using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The player's body in the tide, whichever way it is drawn: the flat cell of the first sizes, or the
    /// jointed body of the later ones. One body length long, facing +Z in its own space, so the wanderer and
    /// the genome editor can treat both alike.
    /// </summary>
    public interface ITideBody
    {
        Transform transform { get; }
        GameObject gameObject { get; }

        /// <summary>How high the body's middle rides off the ground, in body lengths, legs included.</summary>
        float Stance { get; }

        /// <summary>Height above the body's middle, in body lengths, of the surface the editor places parts on.</summary>
        float PickHeight { get; }

        void Punch(float amount);
        void Flash(float amount);
        /// <summary>Lunges the jaws forward and closes them.</summary>
        void Snap();
        /// <summary>Advances the body's motion. pace is 0 at rest and 1 at top speed.</summary>
        void Animate(float dt, float pace);

        /// <summary>Half the width of the body at a point along it, in body lengths.</summary>
        float HalfWidth(float along);
        /// <summary>Where on the body a point in its own space lies: along it, on its back or flank, and which side.</summary>
        (float along, float lift, int side) Locate(Vector3 local);
        /// <summary>The point on the body for a gene's coordinates, in the body's own space, and the way out of it. Side 0 is the midline.</summary>
        (Vector3 at, Vector3 normal) Surface(float along, float lift, int side);
    }
}
