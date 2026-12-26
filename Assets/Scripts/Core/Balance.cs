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
        /// <summary>Where else the body could have been between the same holds.</summary>
        static readonly Vector3[] Places = { new Vector3(0f, -0.15f, 0f), new Vector3(0f, -0.3f, 0f), new Vector3(-0.15f, 0f, 0f), new Vector3(0.15f, 0f, 0f) };
        static readonly HoldData Foothold = HoldCatalog.Get(HoldKind.Foothold).Data;

        readonly ClimberBody body;
        readonly EffortSolver moving = new EffortSolver(), probe = new EffortSolver();
        readonly Contact[] contacts = new Contact[4];
        Vector3 lastPush;
        /// <summary>The same holds as strong as they are now. A grip taken a moment ago is weaker.</summary>
        readonly Contact[] fresh = new Contact[4];
        readonly Contact[] without = new Contact[4];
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
        /// <summary>The same against rested limbs. Below the critical load of the tuning all of them get their strength back.</summary>
        public float StillLoad { get; private set; }
        public float Residual { get; private set; }
        public float Wobble { get; private set; }
        /// <summary>Seconds of grace that are gone. What happens over the limit in the tuning is up to FallJudge.</summary>
        public float GraceUsed { get; private set; }
        public Vector3 ForceDeficit => moving.ForceDeficit;
        public Vector3 MomentError => moving.MomentError;
        /// <summary>Contacts of the last solution, see ClimberBody.ContactMask.</summary>
        public int SolvedMask { get; private set; }

        public Balance(ClimberBody body) => this.body = body;

        /// <summary>What this step has cost. Call after its forces: they include every jerk of the body, so speed costs strength and balance.</summary>
        public void Spend(float dt)
        {
            ClimberTuning tuning = body.Tuning;
            foreach (LimbData limb in body.Limbs)
            {
                if (tuning.fatigue)
                {
                    // Against the rested limb, or a tired one would empty itself faster and faster.
                    limb.Energy = Fatigue.Step(limb.Energy, limb.Use * Fatigue.Strength(limb.Energy, tuning), dt, tuning);
                }
                limb.Grip = tuning.gripTime > 0f ? Mathf.MoveTowards(limb.Grip, 1f, dt * (1f - tuning.gripStart) / tuning.gripTime) : 1f;
            }
            float over = Residual / tuning.residualTolerance;
            GraceUsed = over > 1f ? GraceUsed + dt * Mathf.Min(over, tuning.graceSpeed) : Mathf.Max(0f, GraceUsed - tuning.graceReturn * dt);
        }

        /// <summary>Nothing holds the body and nothing is missing: it falls as every body does.</summary>
        public void InTheAir()
        {
            foreach (LimbData limb in body.Limbs)
            {
                limb.Force = Vector3.zero;
                limb.Use = limb.MuscleUse = limb.Slip = 0f;
            }
            SolvedMask = 0;
            Residual = StillResidual = StillStrain = StillLoad = Wobble = 0f;
            System.Array.Clear(wobbleSamples, 0, wobbleSamples.Length);
        }

        public void LeaveGrace(float seconds) => GraceUsed = Mathf.Max(0f, body.Tuning.grace - seconds);

        /// <summary>How much balance would be missing now, if one trouble went away and everything else stayed.</summary>
        public float ResidualWithout(FallReason trouble)
        {
            if (trouble != FallReason.OffBalance) return ResidualWithout(trouble, Vector3.zero);
            float least = float.PositiveInfinity;
            foreach (Vector3 place in Places) least = Mathf.Min(least, ResidualWithout(trouble, place));
            return least;
        }

        float ResidualWithout(FallReason trouble, Vector3 moved)
        {
            int count = 0;
            Vector3 com = body.Pose.CenterOfMass + moved;
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.State != LimbState.Planted) continue;
                bool hand = limb.Id.IsHand();
                Vector3 root = body.Hips + body.Root(limb) + moved;
                HoldData hold = body.Holds[limb.Hold];
                if (trouble == FallReason.BadFeet && !hand) hold = Foothold;
                Vector3 axis = body.GripPoint(limb, limb.Hold) - root, direction = hold.DirectionFor(limb.Id);
                // The same hold, but turned to the arm. A sloper stays a sloper.
                if (trouble == FallReason.BadAngle && hand)
                    direction = (Vector3)(((Vector2)axis).normalized * ((Vector2)direction).magnitude) + Vector3.forward * direction.z;
                float strength = trouble == FallReason.Tired ? 1f : Fatigue.Strength(limb.Energy, body.Tuning);
                float grip = trouble == FallReason.TooFast ? 1f : limb.Grip;
                without[count++] = new Contact
                {
                    Position = root + axis, Direction = direction, Friction = hold.Friction,
                    Capacity = hold.Capacity(limb.Id) * GripQuality.Evaluate(direction, hold.Friction, hand ? axis : -axis) * strength * grip,
                    Muscle = hand || trouble == FallReason.Bent || !body.Tuning.fatigue ? 0f : body.MuscleLimit(limb, root + axis, root) * strength
                };
            }
            count = AddLeaningFeet(without, count, moved);
            Vector3 push = trouble == FallReason.TooFast ? Vector3.zero : lastPush;
            return probe.Solve(without, count, com, body.Up + push, 10, 50, false);
        }

        /// <summary>The wall behind the feet of a body that hangs on its hands. After the limbs that hold on.</summary>
        int AddLeaningFeet(Contact[] to, int count, Vector3 moved)
        {
            for (int i = 2; i < 4; i++)
                if (body.Leans(body.Limbs[i], body.Limbs[i].Tip, out Contact wall))
                {
                    wall.Position += new Vector3(moved.x, moved.y, 0f);
                    to[count++] = wall;
                }
            return count;
        }

        /// <param name="push">What the holds have to give on top of the weight.</param>
        /// <param name="warmStart">Go on from the last solution, if it was for the same limbs.</param>
        public void Solve(Vector3 push, bool warmStart)
        {
            int count = 0, mask = body.ContactMask;
            lastPush = push;
            foreach (LimbData limb in body.Limbs)
            {
                limb.Force = Vector3.zero;
                limb.Use = limb.MuscleUse = limb.Slip = 0f;
                if (limb.State != LimbState.Planted) continue;
                Vector3 root = body.Hips + body.Root(limb);
                contacts[count] = body.ContactOf(limb, root);
                along[count] = (limb.Id.IsHand() ? contacts[count].Position - root : root - contacts[count].Position).normalized;
                limb.Quality = contacts[count].Capacity / (body.Holds[limb.Hold].Capacity(limb.Id) * Fatigue.Strength(limb.Energy, body.Tuning));
                fresh[count] = contacts[count];
                fresh[count].Capacity *= limb.Grip;
                holding[count++] = limb;
            }
            int all = AddLeaningFeet(contacts, count, Vector3.zero);
            for (int c = count; c < all; c++) fresh[c] = contacts[c];

            // A solution for other limbs is a bad starting point.
            bool warm = warmStart && mask == SolvedMask;
            SolvedMask = mask;
            int outer = warm ? 3 : 10, inner = warm ? 20 : 50;
            Vector3 com = body.Pose.CenterOfMass;
            Residual = moving.Solve(fresh, all, com, body.Up + push, outer, inner, warm);
            for (int c = 0; c < count; c++)
            {
                holding[c].Force = moving.Forces[c];
                float load = moving.Forces[c].magnitude;
                holding[c].Use = load / contacts[c].Limit;
                holding[c].MuscleUse = contacts[c].Muscle > 0f ? load / contacts[c].Muscle : 0f;
                // A limb that carries nothing has no force to judge. It would push along itself, and on a foothold turned upside down it slips off.
                Vector3 way = moving.Forces[c] + along[c] * UnloadedForce;
                holding[c].Slip = Vector3.Angle(way, contacts[c].Direction) * Mathf.Deg2Rad / Mathf.Atan(contacts[c].Friction);
            }

            StillResidual = Still.Solve(contacts, all, com, body.Up, outer, inner, warm);
            StillStrain = StillLoad = 0f;
            for (int c = 0; c < count; c++)
            {
                StillStrain = Mathf.Max(StillStrain, Still.Forces[c].magnitude / contacts[c].Capacity);
                StillLoad = Mathf.Max(StillLoad, Still.Forces[c].magnitude / contacts[c].Limit * Fatigue.Strength(holding[c].Energy, body.Tuning));
            }

            // One push per step: all four directions are fresh after four steps.
            probe.CopyStateFrom(Still);
            wobbleSamples[wobbleIndex] = probe.Solve(contacts, all, com, body.Up - Pushes[wobbleIndex], 5, 25, true);
            wobbleIndex = (wobbleIndex + 1) % 4;
            Wobble = Mathf.Max(Mathf.Max(wobbleSamples[0], wobbleSamples[1]), Mathf.Max(wobbleSamples[2], wobbleSamples[3]));
        }
    }
}
