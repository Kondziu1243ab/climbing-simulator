using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// The rope of an auto belay: it hangs from the top of the wall, takes in its own slack and catches a body that falls.
    /// It is a soft spring that only pulls. The same for the ragdoll and for a fall without a scene.
    /// </summary>
    public static class Rope
    {
        /// <summary>How much longer it is with a body that hangs still (m). Shorter, and it stops the body like a wall.</summary>
        public const float Give = 0.25f;
        /// <summary>The largest pull (BW). A bigger one would tear at the joints.</summary>
        public const float Strongest = 3.5f;
        // Part of the critical damping: a body bounces once and hangs. The damping starts softly in the first centimetres.
        const float Damping = 0.5f, SoftStart = 0.1f;

        /// <summary>Pull in body weights.</summary>
        /// <param name="stretch">How much longer it is than without a load (m). Below zero it is slack.</param>
        /// <param name="speed">How fast it gets longer (m/s).</param>
        public static float Tension(float stretch, float speed)
        {
            if (stretch <= 0f) return 0f;
            float damping = 2f * Damping / Mathf.Sqrt(BodyMotion.Gravity * Give) * Mathf.Min(1f, stretch / SoftStart);
            return Mathf.Clamp(stretch / Give + damping * speed, 0f, Strongest);
        }
    }
}
