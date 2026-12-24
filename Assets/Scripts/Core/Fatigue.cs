using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// How one limb gets tired and rests, the same as in fatigue_model.py. Energy goes from 1 (rested) to 0 (empty).
    /// Above the critical load the limb uses up its reserve, below it the reserve comes back, slower and slower.
    /// A tired limb holds less, so the others take the weight over. Nothing falls because of the energy itself.
    /// </summary>
    public static class Fatigue
    {
        /// <param name="use">Load as a part of what this grip holds when it is rested, in the same pose. Not of what it holds now.</param>
        public static float Step(float energy, float use, float dt, ClimberTuning tuning)
        {
            float over = use - tuning.criticalLoad;
            float rate = over > 0f ? -over : -over * tuning.recovery * (1f - energy);
            return Mathf.Clamp01(energy + rate / tuning.reserve * dt);
        }

        /// <summary>Part of the strength that is left. An empty limb still holds the critical load, so there is always a way back.</summary>
        public static float Strength(float energy, ClimberTuning tuning) =>
            tuning.fatigue ? tuning.criticalLoad + (1f - tuning.criticalLoad) * energy : 1f;
    }
}
