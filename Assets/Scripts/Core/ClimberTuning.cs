using System;

namespace ClimbingSim.Core
{
    /// <summary>Everything we tune on the pad. Starting values are ours, not Cairn's.</summary>
    [Serializable]
    public sealed class ClimberTuning
    {
        // Selected limb
        public float limbSpeed = 1.3f;
        public float magnetRadius = 0.12f;
        public float aimLead = 0.25f;
        public float placeSpeed = 4f;

        // Body weight
        public float bodyResponse = 7f;
        public float strainedResponse = 4f;
        public float damping = 0.9f;
        public float unstableDamping = 0.3f;
        public float maxAcceleration = 7f;
        public float reactionTime = 0.12f;
        public float sag = 0.10f;
        public float torsoSwing = 1f;

        // Hips on the stick: open design question, so it can be switched off.
        public bool hipStick = true;
        public float hipRange = 0.20f;

        // Pose search
        public float residualWeight = 20f;
        public float reachWeight = 1000f;
        public float comfortWeight = 0.08f;
        public float residualTolerance = 0.08f;
    }
}
