using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>How well a hold suits the body position. Same formula as quality() in effort_solver.py.</summary>
    public static class GripQuality
    {
        public const float Min = 0.35f;

        /// <param name="limbAxis">Hand: shoulder to hand (the arm pulls). Foot: foot to hip (the leg pushes).</param>
        public static float Evaluate(Vector3 direction, float friction, Vector3 limbAxis)
        {
            float cos = Vector3.Dot(direction, limbAxis) / Mathf.Max(direction.magnitude * limbAxis.magnitude, 1e-6f);
            float outside = Mathf.Max(0f, Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) - Mathf.Atan(friction));
            return Min + (1f - Min) * Mathf.Max(0f, Mathf.Cos(outside));
        }
    }
}
