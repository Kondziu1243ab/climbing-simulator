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
        /// <summary>Degrees of body turn for one BW·m of moment above the tolerance (the barn door).</summary>
        public float turnGain = 900f;
        /// <summary>Degrees of body turn towards the wall when a hand reaches as far as it can.</summary>
        public float reachTurn = 10f;

        // Hips on the stick: open design question, so it can be switched off.
        public bool hipStick = true;
        public float hipRange = 0.20f;

        // Pose search
        /// <summary>How much the hips look for balance and rest on their own. At 0 they only follow the reaching limb.</summary>
        public float hipAssist = 1f;
        public float residualWeight = 20f;
        public float reachWeight = 1000f;
        /// <summary>On hard holds the hips do not hang lower than they have to, because one arm could not lift them again.</summary>
        public float heightWeight = 1.2f;
        /// <summary>Missing balance (BW) that still counts as holding on.</summary>
        public float residualTolerance = 0.08f;
    }
}
