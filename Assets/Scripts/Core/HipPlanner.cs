using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>Brain 1: where the hips want to be. A pattern search that goes on from step to step.</summary>
    sealed class HipPlanner
    {
        const int ProbeOuter = 4, ProbeInner = 20;
        // Probes stop before full convergence. Without this allowance every step away from the plan looks unbalanced.
        const float ProbeNoise = 0.005f;
        // Without the long steps the hips stay low under a hold that is good only from above.
        // The first one is for a body on four holds: with a limb in the air such a jump would tear off the rest.
        static readonly float[] Sizes = { 0.5f, 0.25f, 0.12f, 0.06f, 0.03f, 0.015f };
        static readonly Vector3[] Directions =
            { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        readonly ClimberBody body;
        readonly Balance balance;
        readonly EffortSolver probe = new EffortSolver();
        readonly Contact[] contacts = new Contact[4];
        int step;

        public Vector3 Plan { get; private set; }

        public HipPlanner(ClimberBody body, Balance balance)
        {
            this.body = body;
            this.balance = balance;
            Plan = body.Hips;
        }

        /// <summary>One round of search around the current plan, warm started from the real forces.</summary>
        public void Search()
        {
            Plan = body.ClampToReach(Plan);
            if (step == 0 && body.PlantedMask != 0b1111) step = 1;
            float best = Cost(Plan) - 2e-3f;
            Vector3 center = Plan;
            bool improved = false;
            float size = Sizes[step];
            foreach (Vector3 direction in Directions)
            {
                Vector3 candidate = body.ClampToReach(center + direction * size);
                float cost = Cost(candidate);
                if (cost >= best) continue;
                best = cost;
                Plan = candidate;
                improved = true;
            }
            if (!improved) step = (step + 1) % Sizes.Length;
        }

        float Cost(Vector3 hips)
        {
            ClimberTuning tuning = body.Tuning;
            int count = 0;
            float cost = 0f, effort = -tuning.heightWeight * Mathf.InverseLerp(0.4f, 1f, balance.StillStrain) * hips.y;
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.State == LimbState.Free) continue;
                bool planted = limb.State == LimbState.Planted;
                float distance = (body.Target(limb) - (hips + body.Root(limb))).magnitude, reach = limb.Reach;
                float tooFar = Mathf.Max(0f, distance - (planted ? reach : reach * 0.95f));
                float tooClose = Mathf.Max(0f, BodyModel.Fold(limb.Id) - distance);
                cost += tuning.reachWeight * (tooFar * tooFar + tooClose * tooClose);
                if (planted) contacts[count++] = body.ContactOf(limb, hips);
            }
            if (count == 0) return cost;
            probe.CopyStateFrom(balance.Still);
            float residual = probe.Solve(contacts, count, hips + body.ComOffset, body.Up, ProbeOuter, ProbeInner, true);
            for (int c = 0; c < count; c++)
            {
                float u = probe.Forces[c].magnitude / contacts[c].Capacity;
                effort += u * u;
            }
            return cost + tuning.hipAssist * (effort + tuning.residualWeight * Mathf.Max(0f, residual - ProbeNoise));
        }
    }
}
