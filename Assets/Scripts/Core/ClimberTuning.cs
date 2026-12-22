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
        /// <summary>A faster body would throw itself off weak holds.</summary>
        public float maxAcceleration = 3f;
        public float reactionTime = 0.12f;
        public float sag = 0.05f;
        public float torsoSwing = 1f;

        // Hips on the stick: open design question, so it can be switched off.
        public bool hipStick = true;
        public float hipRange = 0.20f;

        // Pose search
        public float residualWeight = 20f;
        public float reachWeight = 1000f;
        /// <summary>On hard holds the hips do not hang lower than they have to, because one arm could not lift them again.</summary>
        public float heightWeight = 1.2f;
        /// <summary>Missing balance (BW) that still counts as holding on.</summary>
        public float residualTolerance = 0.08f;
    }
}
