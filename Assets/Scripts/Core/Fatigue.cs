using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// How one limb gets tired and rests, the same as in fatigue_model.py. Energy goes from 1 (rested) to 0 (empty).
    /// Above the critical load the limb uses up its reserve, below it the reserve comes back.
    /// A tired limb holds less, so the others take the weight over. Nothing falls because of the energy itself.
    /// </summary>
    public static class Fatigue
    {
        /// <param name="use">Load as a part of what this grip holds when it is rested, in the same pose. Not of what it holds now.</param>
        public static float Step(float energy, float use, float dt, ClimberTuning tuning)
        {
            float over = use - tuning.criticalLoad;
            float rate = over > 0f ? -over : -over * tuning.recovery;
            return Mathf.Clamp01(energy + rate / tuning.reserve * dt);
        }

        /// <summary>
        /// The force (BW) that the thigh of a rested leg can give, whatever the leg stands on. The further the knee is from the line
        /// between the hip and the ankle, the longer the lever. A straight leg rests on its bones, a bent one works.
        /// </summary>
        public static float MuscleLimit(float hipToAnkle, ClimberTuning tuning)
        {
            const float bone = (BodyModel.Thigh + BodyModel.Shank) / 2f;
            return tuning.kneeStrength / Mathf.Max(Mathf.Sqrt(Mathf.Max(0f, bone * bone - hipToAnkle * hipToAnkle / 4f)), 1e-4f);
        }

        /// <summary>Part of the strength that is left. An empty limb still holds the critical load, so there is always a way back.</summary>
        public static float Strength(float energy, ClimberTuning tuning) =>
            tuning.fatigue ? tuning.criticalLoad + (1f - tuning.criticalLoad) * energy : 1f;
    }
}
