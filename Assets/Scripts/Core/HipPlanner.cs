using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>Brain 1: where the hips want to be. A pattern search that goes on from step to step.</summary>
    sealed class HipPlanner
    {
        const int ProbeOuter = 4, ProbeInner = 20, ReadyOuter = 3, ReadyInner = 15;
        // Probes stop before full convergence. Without this allowance every step away from the plan looks unbalanced.
        const float ProbeNoise = 0.005f, ReadyNoise = 0.02f;
        // A limb almost at its full length rests on its bones.
        const float Extended = 0.96f;
        // With a hand on its way the legs push the body up past the other hand, whose elbow then needs more room.
        const float ReachingRoom = 2f;
        // With both hands on one hold the elbows meet in front of the chest. The body leans back this much further from the wall.
        const float SharedRoom = 0.2f;
        // A hand this far on the other side of its shoulder lies across the whole chest. With a foot in the air almost every place costs
        // the same, so without this the body drifts even 40 cm aside.
        const float CrossedArm = 2f * BodyModel.ShoulderHalfWidth + 0.07f, CrossedArmWeight = 2f;
        // A folded hand on the inner side of its shoulder: when it goes up past the shoulder, the elbow ends on the wrong side, over the head.
        // So close to the wall it has no way back. Up to InnerSide it does no harm. A hand far above or below its shoulder is not folded.
        const float InnerSide = 0.03f, InnerSideWeight = 20f, FoldedFrom = 0.3f, Folded = 0.15f;
        // Without the long steps the hips stay low under a hold that is good only from above.
        // The first one is for a body on four holds: with a limb in the air such a jump would tear off the rest.
        static readonly float[] Sizes = { 0.5f, 0.25f, 0.12f, 0.06f, 0.03f, 0.015f };
        static readonly Vector3[] Directions =
            { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        readonly ClimberBody body;
        readonly Balance balance;
        readonly EffortSolver probe = new EffortSolver(), trial = new EffortSolver();
        readonly EffortSolver[] without = { new EffortSolver(), new EffortSolver(), new EffortSolver(), new EffortSolver() };
        readonly Contact[] contacts = new Contact[4], next = new Contact[4], rest = new Contact[3];
        readonly float[] bends = new float[4];
        /// <summary>How much the thigh of each leg counts, from 0 (rested) to 1 (half of the strength is gone).</summary>
        readonly float[] burning = new float[4];
        bool withoutIsWarm;
        int step;

        public Vector3 Plan { get; private set; }

        public HipPlanner(ClimberBody body, Balance balance)
        {
            this.body = body;
            this.balance = balance;
            Plan = body.Hips;
        }

        /// <summary>After a jump the old plan is far below.</summary>
        public void StartFrom(Vector3 hips)
        {
            Plan = hips;
            step = 1;
        }

        /// <summary>One round of search around the current plan, warm started from the real forces.</summary>
        public void Search()
        {
            Plan = body.ClampToReach(Plan);
            if (step == 0 && body.PlantedMask != 0b1111) step = 1;
            float best = Cost(Plan, float.PositiveInfinity, true) - 2e-3f;
            Vector3 center = Plan;
            bool improved = false;
            float size = Sizes[step];
            foreach (Vector3 direction in Directions)
            {
                Vector3 candidate = body.ClampToReach(center + direction * size);
                float cost = Cost(candidate, best);
                if (cost >= best) continue;
                best = cost;
                Plan = candidate;
                improved = true;
            }
            if (!improved) step = (step + 1) % Sizes.Length;
        }

        /// <summary>Stops as soon as the cost is over the limit.</summary>
        float Cost(Vector3 hips, float limit, bool isPlan = false)
        {
            ClimberTuning tuning = body.Tuning;
            int count = 0, soon = 0;
            // Comfort counts less and less as the holds get to their limits: there the body goes where it can hold on at all.
            float strain = Mathf.InverseLerp(0.3f, 1f, balance.StillStrain), comfort = 1f - strain;
            float armRoom = comfort * tuning.armRoomWeight * (body.HandsPlanted ? 1f : ReachingRoom);
            // Without feet a straight arm is the best place, and it is the lowest one.
            float cost = 0f, effort = body.HangsOnHands ? 0f : -tuning.heightWeight * strain * hips.y;
            float wallRoom = tuning.wallRoom + (HandsShare() ? SharedRoom : 0f), tight = Mathf.Max(0f, wallRoom - hips.z);
            effort += comfort * tuning.wallRoomWeight * tight * tight;
            float legEffort = comfort * tuning.legEffort;
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.State == LimbState.Free) continue;
                bool planted = limb.State == LimbState.Planted;
                Vector3 root = hips + body.Root(limb);
                int hold = body.NextHold(limb);
                if (hold >= 0) next[soon++] = body.ContactOf(limb, hold, root);
                float distance = (body.Target(limb) - root).magnitude, reach = limb.Reach;
                float tooFar = Mathf.Max(0f, distance - (planted ? reach : reach * 0.95f));
                float tooClose = Mathf.Max(0f, BodyModel.Fold(limb.Id) - distance);
                cost += tuning.reachWeight * (tooFar * tooFar + tooClose * tooClose);
                if (limb.Id.IsHand())
                {
                    Vector3 target = body.Target(limb);
                    float inwards = limb.Id.Side() * (root.x - target.x);
                    float across = Mathf.Max(0f, inwards - CrossedArm), inner = Mathf.Max(0f, inwards - InnerSide);
                    effort += CrossedArmWeight * across * across;
                    // With the other arm hanging down the body belongs below the only hand, wherever its elbow goes.
                    if (body.Limbs[1 - (int)limb.Id].State != LimbState.Free)
                        effort += InnerSideWeight * Mathf.InverseLerp(FoldedFrom, Folded, Mathf.Abs(target.y - root.y)) * inner * inner;
                }
                if (!planted) continue;
                // Without the sideways part: a body that steps aside to make room or to stretch its legs is off its feet.
                Vector3 line = body.Target(limb) - root;
                float square = line.y * line.y + line.z * line.z, straight = reach * reach * Extended * Extended;
                if (limb.Id.IsHand())
                {
                    float cramped = Mathf.Max(0f, tuning.armRoom - Mathf.Sqrt(square));
                    effort += armRoom * cramped * cramped;
                    bends[count] = strain * tuning.armEffort * Mathf.Max(0f, straight - distance * distance);
                }
                else bends[count] = legEffort * Mathf.Max(0f, straight - square);
                burning[count] = Mathf.Clamp01((1f - limb.Energy) * 2f);
                contacts[count++] = next[soon - 1];
            }
            if (count == 0) return cost;
            int all = count;
            for (int i = 2; i < 4; i++)
                if (body.Leans(body.Limbs[i], body.Limbs[i].Tip, out Contact wall))
                {
                    wall.Position += new Vector3(hips.x - body.Hips.x, hips.y - body.Hips.y, 0f);
                    contacts[all++] = wall;
                }
            probe.CopyStateFrom(balance.Still);
            float residual = probe.Solve(contacts, all, hips + body.ComOffset, body.Up, ProbeOuter, ProbeInner, true);
            for (int c = 0; c < count; c++)
            {
                float load = probe.Forces[c].magnitude, use = load / contacts[c].Capacity;
                // Rested thighs do not matter here, or the body would spare them and hang on its hands. Tired ones have to get straight to rest.
                if (contacts[c].Muscle > 0f) use = Mathf.Max(use, burning[c] * load / contacts[c].Muscle);
                effort += use * use + load * load * bends[c];
            }
            cost += tuning.hipAssist * (effort + tuning.residualWeight * Mathf.Max(0f, residual - ProbeNoise));
            if (soon == 4 && cost < limit) cost += tuning.hipAssist * tuning.readyWeight * MissingWithoutOne(hips + body.ComOffset, isPlan);
            withoutIsWarm = soon == 4;
            return cost;
        }

        /// <summary>Both hands are on one hold, or the second one is on its way to it.</summary>
        bool HandsShare()
        {
            LimbData left = body.Limbs[0], right = body.Limbs[1];
            return body.IsShared(left, body.NextHold(left)) || body.IsShared(right, body.NextHold(right));
        }

        /// <summary>
        /// The balance that is missing after letting go of a limb, added up for all four. Places that rest equally well
        /// differ a lot in it, so for almost nothing the body stands where any limb can move next.
        /// Every place starts from the forces of the plan. Started from each other, two places would take turns as the best.
        /// </summary>
        float MissingWithoutOne(Vector3 com, bool isPlan)
        {
            float sum = 0f;
            for (int k = 0; k < 4; k++)
            {
                if (body.Limbs[k].State != LimbState.Planted) continue;
                int n = 0;
                for (int c = 0; c < 4; c++) if (c != k) rest[n++] = next[c];
                EffortSolver solver = without[k];
                if (!isPlan) (solver = trial).CopyStateFrom(without[k]);
                float missing = withoutIsWarm
                    ? solver.Solve(rest, 3, com, body.Up, ReadyOuter, ReadyInner, true)
                    : solver.Solve(rest, 3, com, body.Up, 10, 50, false);
                sum += Mathf.Max(0f, missing - ReadyNoise);
            }
            return sum;
        }
    }
}
