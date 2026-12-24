using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>Brain 2: what every hold has to give, how much balance is missing and how much is left.</summary>
    sealed class Balance
    {
        static readonly Vector3[] Pushes =
            { new Vector3(0.1f, 0, 0), new Vector3(-0.1f, 0, 0), new Vector3(0, 0, 0.1f), new Vector3(0, 0, -0.1f) };

        // How much the way of the limb itself counts next to its load (BW). It decides only when the limb hardly touches its hold.
        const float UnloadedForce = 0.02f;

        readonly ClimberBody body;
        readonly EffortSolver moving = new EffortSolver(), probe = new EffortSolver();
        readonly Contact[] contacts = new Contact[4];
        /// <summary>The same holds as strong as they are now. A grip taken a moment ago is weaker.</summary>
        readonly Contact[] fresh = new Contact[4];
        readonly LimbData[] holding = new LimbData[4];
        /// <summary>Which way each of them can push the body: an arm pulls it to the hand, a leg pushes it off the foot.</summary>
        readonly Vector3[] along = new Vector3[4];
        readonly float[] wobbleSamples = new float[4];
        int wobbleIndex;

        /// <summary>The same limbs with the body at rest and with settled grips, used to plan and to judge stability.</summary>
        public EffortSolver Still { get; } = new EffortSolver();
        public float StillResidual { get; private set; }
        /// <summary>The highest load / cap at rest.</summary>
        public float StillStrain { get; private set; }
        public float Residual { get; private set; }
        public float Wobble { get; private set; }
        /// <summary>Seconds of grace that are gone. Over the limit in the tuning the climber falls (plan 3.5).</summary>
        public float GraceUsed { get; private set; }
        public Vector3 ForceDeficit => moving.ForceDeficit;
        public Vector3 MomentError => moving.MomentError;
        /// <summary>Limbs of the last solution.</summary>
        public int SolvedMask { get; private set; }

        public Balance(ClimberBody body) => this.body = body;

        /// <summary>What this step has cost. Call after its forces: they include every jerk of the body, so speed costs strength and balance.</summary>
        public void Spend(float dt)
        {
            ClimberTuning tuning = body.Tuning;
            foreach (LimbData limb in body.Limbs)
            {
                if (tuning.fatigue) limb.Energy = Fatigue.Step(limb.Energy, limb.Use * Fatigue.Strength(limb.Energy, tuning), dt, tuning);
                limb.Grip = tuning.gripTime > 0f ? Mathf.MoveTowards(limb.Grip, 1f, dt * (1f - tuning.gripStart) / tuning.gripTime) : 1f;
            }
            float over = Residual / tuning.residualTolerance;
            GraceUsed = over > 1f ? GraceUsed + dt * Mathf.Min(over, tuning.graceSpeed) : Mathf.Max(0f, GraceUsed - tuning.graceReturn * dt);
        }

        /// <param name="push">What the holds have to give on top of the weight.</param>
        /// <param name="warmStart">Go on from the last solution, if it was for the same limbs.</param>
        public void Solve(Vector3 push, bool warmStart)
        {
            int count = 0, mask = body.PlantedMask;
            foreach (LimbData limb in body.Limbs)
            {
                limb.Force = Vector3.zero;
                limb.Use = limb.Slip = 0f;
                if (limb.State != LimbState.Planted) continue;
                Vector3 root = body.Hips + body.Root(limb);
                contacts[count] = body.ContactOf(limb, root);
                along[count] = (limb.Id.IsHand() ? contacts[count].Position - root : root - contacts[count].Position).normalized;
                limb.Quality = contacts[count].Capacity / (body.Holds[limb.Hold].Capacity(limb.Id) * Fatigue.Strength(limb.Energy, body.Tuning));
                fresh[count] = contacts[count];
                fresh[count].Capacity *= limb.Grip;
                holding[count++] = limb;
            }

            // A solution for other limbs is a bad starting point.
            bool warm = warmStart && mask == SolvedMask;
            SolvedMask = mask;
            int outer = warm ? 3 : 10, inner = warm ? 20 : 50;
            Vector3 com = body.Pose.CenterOfMass;
            Residual = moving.Solve(fresh, count, com, body.Up + push, outer, inner, warm);
            for (int c = 0; c < count; c++)
            {
                holding[c].Force = moving.Forces[c];
                holding[c].Use = moving.Forces[c].magnitude / contacts[c].Capacity;
                // A limb that carries nothing has no force to judge. It would push along itself, and on a foothold turned upside down it slips off.
                Vector3 way = moving.Forces[c] + along[c] * UnloadedForce;
                holding[c].Slip = Vector3.Angle(way, contacts[c].Direction) * Mathf.Deg2Rad / Mathf.Atan(contacts[c].Friction);
            }

            StillResidual = Still.Solve(contacts, count, com, body.Up, outer, inner, warm);
            StillStrain = 0f;
            for (int c = 0; c < count; c++)
                StillStrain = Mathf.Max(StillStrain, Still.Forces[c].magnitude / contacts[c].Capacity);

            // One push per step: all four directions are fresh after four steps.
            probe.CopyStateFrom(Still);
            wobbleSamples[wobbleIndex] = probe.Solve(contacts, count, com, body.Up - Pushes[wobbleIndex], 5, 25, true);
            wobbleIndex = (wobbleIndex + 1) % 4;
            Wobble = Mathf.Max(Mathf.Max(wobbleSamples[0], wobbleSamples[1]), Mathf.Max(wobbleSamples[2], wobbleSamples[3]));
        }
    }
}
