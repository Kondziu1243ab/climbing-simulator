using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>A hold in wall space.</summary>
    public struct HoldData
    {
        public Vector3 Position;
        public Vector3 Direction;
        public float Friction;
        public float Capacity;
        public bool ForHands;
    }

    public struct ClimberInput
    {
        /// <summary>Left stick in wall space: x right, y up.</summary>
        public Vector2 Move;
        /// <summary>Limb whose button is held, or null.</summary>
        public Limb? Selected;
    }

    public enum LimbState { Planted, Moving, Placing }

    /// <summary>
    /// The climber on the wall, without MonoBehaviour. Order: input, hold choice, pose, forces, state.
    /// Fatigue and falling belong to stage 3, so an unbalanced body only sags and swings.
    /// </summary>
    public sealed class ClimberSimulation
    {
        const float Gravity = 9.81f, Hover = 0.05f, JoltTime = 0.05f, ReachMargin = 0.002f;
        const int ProbeOuter = 4, ProbeInner = 20;
        // Probes stop before full convergence. Without this allowance every step away from the plan looks unbalanced.
        const float ProbeNoise = 0.005f;
        // Without the long steps the hips stay low under a hold that is good only from above.
        // The first one is for a body on four holds: with a limb in the air such a jump would tear off the rest.
        static readonly float[] SearchSteps = { 0.5f, 0.25f, 0.12f, 0.06f, 0.03f, 0.015f };
        static readonly Vector3[] SearchDirections =
            { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        static readonly Vector3[] Pushes =
            { new Vector3(0.1f, 0, 0), new Vector3(-0.1f, 0, 0), new Vector3(0, 0, 0.1f), new Vector3(0, 0, -0.1f) };

        readonly IReadOnlyList<HoldData> holds;
        // solver: the moving body. still: the same limbs at rest, used to plan and to judge stability.
        readonly EffortSolver solver = new EffortSolver(), still = new EffortSolver(), probe = new EffortSolver();
        readonly Contact[] contacts = new Contact[4], probeContacts = new Contact[4];
        readonly int[] contactLimb = new int[4];
        readonly Vector3[] tips = new Vector3[4], forces = new Vector3[4];
        readonly float[] quality = new float[4], use = new float[4], wobbleSamples = new float[4];
        readonly LimbState[] states = new LimbState[4];
        readonly int[] hold = new int[4];

        Vector3 velocity, plan, comOffset, missingForce, push, jolt, aim, torsoAngles, torsoVelocity;
        float stillStrain, stillResidual;
        int activeLimb = -1, plantedMask, solvedMask, searchStep, wobbleIndex;

        public ClimberTuning Tuning { get; }
        /// <summary>Direction opposite to gravity in wall space. Tilts for overhangs.</summary>
        public Vector3 Up { get; }
        public SkeletonPose Pose { get; } = new SkeletonPose();

        public Vector3 Hips { get; private set; }
        public Vector3 HipsTarget { get; private set; }
        public Vector3 Velocity => velocity;
        public Limb? ActiveLimb => activeLimb < 0 ? (Limb?)null : (Limb)activeLimb;
        /// <summary>Where the stick points. May run ahead of the limb when the body has to follow.</summary>
        public Vector3 Aim => aim;
        /// <summary>Hold that will be taken when the button is released, or -1.</summary>
        public int Candidate { get; private set; } = -1;
        /// <summary>How well the candidate suits the present position of the body.</summary>
        public float CandidateQuality { get; private set; }
        /// <summary>Hold near the aim that the body cannot reach yet, or -1.</summary>
        public int OutOfReach { get; private set; } = -1;
        public float Residual { get; private set; }
        public float Wobble { get; private set; }
        /// <summary>Increases every time a limb takes a new hold.</summary>
        public int GrabCount { get; private set; }
        public Limb LastGrabbed { get; private set; }

        public ClimberSimulation(IReadOnlyList<HoldData> holds, int[] startHolds, Vector3 up, ClimberTuning tuning)
        {
            this.holds = holds;
            Up = up;
            Tuning = tuning;
            float low = float.MaxValue, high = float.MinValue, middle = 0f;
            for (int i = 0; i < 4; i++)
            {
                hold[i] = startHolds[i];
                tips[i] = holds[hold[i]].Position;
                low = Mathf.Min(low, tips[i].y);
                high = Mathf.Max(high, tips[i].y);
                middle += tips[i].x / 4f;
            }
            plantedMask = 0b1111;
            comOffset = new Vector3(0f, BodyModel.SimpleComHeight, 0f);
            Hips = ClampToReach(new Vector3(middle, (low + high) / 2f - BodyModel.SimpleComHeight, 0.3f));
            plan = Hips;
            for (int i = 0; i < 40; i++) PlanHips();
            Hips = HipsTarget = plan;
            Pose.Build(Hips, Quaternion.identity, tips);
            comOffset = Pose.CenterOfMass - Hips;
            SolveForces(false);
        }

        public LimbState State(Limb limb) => states[(int)limb];
        public int HoldOf(Limb limb) => hold[(int)limb];
        public Vector3 Force(Limb limb) => forces[(int)limb];
        public float Quality(Limb limb) => quality[(int)limb];
        /// <summary>load / cap: how close this grip is to its limit right now.</summary>
        public float Use(Limb limb) => use[(int)limb];

        public void Step(in ClimberInput input, float dt)
        {
            Select(input.Selected);
            MoveLimbs(input.Move, dt);
            if (plantedMask != solvedMask) SolveForces(false);  // the search needs forces of the current limbs
            PlanHips();
            PlanHips();
            MoveBody(input, dt);
            BuildPose(dt);
            SolveForces(true);
        }

        // --- Limbs ---

        void Select(Limb? selected)
        {
            int next = selected.HasValue ? (int)selected.Value : -1;
            if (next == activeLimb) return;
            if (activeLimb >= 0) Release();
            if (next < 0) return;
            activeLimb = next;
            aim = tips[next];
            aim.z = 0f;
            if (states[next] == LimbState.Planted)
            {
                // The others need a moment to take over this load, so the body drops and swings.
                missingForce += forces[next];
                plantedMask &= ~(1 << next);
            }
            states[next] = LimbState.Moving;
        }

        void Release()
        {
            if (Candidate >= 0) hold[activeLimb] = Candidate;
            states[activeLimb] = LimbState.Placing;
            activeLimb = -1;
            Candidate = OutOfReach = -1;
        }

        void MoveLimbs(Vector2 move, float dt)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 root = Hips + BodyModel.Root((Limb)i);
                float reach = BodyModel.Reach((Limb)i) - ReachMargin;
                if (states[i] == LimbState.Moving)
                {
                    aim += new Vector3(move.x, move.y, 0f) * (Tuning.limbSpeed * dt);
                    Vector3 reachable = ClampToWallCircle(aim, root, reach);
                    float lead = move.sqrMagnitude > 0.01f ? Tuning.aimLead : 0f;
                    Vector3 ahead = aim - reachable;
                    // The lead shrinks smoothly once the stick is let go.
                    float allowed = lead > 0f ? lead : Mathf.Max(0f, ahead.magnitude - 1.5f * dt);
                    aim = reachable + Vector3.ClampMagnitude(ahead, allowed);
                    FindCandidate(i, reachable);

                    Vector3 tip = reachable;
                    if (Candidate >= 0) tip = Vector3.Lerp(reachable, holds[Candidate].Position, 0.35f);
                    tip.z = Hover;
                    tips[i] = Vector3.MoveTowards(tips[i], ClampToSphere(tip, root, reach), Tuning.placeSpeed * dt);
                }
                else if (states[i] == LimbState.Placing)
                {
                    Vector3 target = holds[hold[i]].Position;
                    tips[i] = Vector3.MoveTowards(tips[i], ClampToSphere(target, root, reach), Tuning.placeSpeed * dt);
                    if ((tips[i] - target).sqrMagnitude > 1e-6f) continue;
                    tips[i] = target;
                    states[i] = LimbState.Planted;
                    plantedMask |= 1 << i;
                    LastGrabbed = (Limb)i;
                    GrabCount++;
                }
            }
        }

        // The aim may run ahead of a stretched limb, so a hold next to the limb itself counts as well.
        void FindCandidate(int limb, Vector3 reachable)
        {
            Candidate = OutOfReach = -1;
            bool hand = ((Limb)limb).IsHand();
            Vector3 root = Hips + BodyModel.Root((Limb)limb);
            float best = float.MaxValue, bestFar = float.MaxValue;
            for (int h = 0; h < holds.Count; h++)
            {
                if (holds[h].ForHands != hand || IsTaken(h, limb)) continue;
                float distance = (holds[h].Position - aim).magnitude;
                Vector3 axis = holds[h].Position - root;
                bool inReach = axis.magnitude <= BodyModel.Reach((Limb)limb) - ReachMargin;
                if (inReach) distance = Mathf.Min(distance, (holds[h].Position - reachable).magnitude);
                if (distance > Tuning.magnetRadius) continue;
                float grip = GripQuality.Evaluate(holds[h].Direction, holds[h].Friction, hand ? axis : -axis);
                float score = distance / Tuning.magnetRadius - 0.3f * grip;
                if (inReach)
                {
                    if (score < best) { best = score; Candidate = h; CandidateQuality = grip; }
                }
                else if (score < bestFar) { bestFar = score; OutOfReach = h; }
            }
            if (Candidate >= 0) OutOfReach = -1;
        }

        bool IsTaken(int h, int limb)
        {
            for (int i = 0; i < 4; i++)
                if (i != limb && hold[i] == h) return true;
            return false;
        }

        static Vector3 ClampToSphere(Vector3 point, Vector3 center, float radius) =>
            center + Vector3.ClampMagnitude(point - center, radius);

        // Keeps a point on the wall within reach by moving it in the plane of the wall.
        static Vector3 ClampToWallCircle(Vector3 point, Vector3 center, float radius)
        {
            var middle = new Vector3(center.x, center.y, point.z);
            float depth = center.z - point.z;
            float inWall = Mathf.Sqrt(Mathf.Max(0f, radius * radius - depth * depth));
            return middle + Vector3.ClampMagnitude(point - middle, inWall);
        }

        // --- Brain 1: where the hips want to be ---

        /// <summary>One round of pattern search around the current plan, warm started from the real forces.</summary>
        void PlanHips()
        {
            plan = ClampToReach(plan);
            if (searchStep == 0 && plantedMask != 0b1111) searchStep = 1;
            float best = PoseCost(plan) - 2e-3f;
            Vector3 center = plan;
            bool improved = false;
            float size = SearchSteps[searchStep];
            foreach (Vector3 direction in SearchDirections)
            {
                Vector3 candidate = ClampToReach(center + direction * size);
                float cost = PoseCost(candidate);
                if (cost >= best) continue;
                best = cost;
                plan = candidate;
                improved = true;
            }
            if (!improved) searchStep = (searchStep + 1) % SearchSteps.Length;
        }

        float PoseCost(Vector3 hips)
        {
            int count = 0;
            float cost = -Tuning.heightWeight * Mathf.InverseLerp(0.4f, 1f, stillStrain) * hips.y;
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                Vector3 root = hips + BodyModel.Root(limb);
                bool planted = (plantedMask & (1 << i)) != 0;
                Vector3 target = states[i] == LimbState.Moving ? aim : holds[hold[i]].Position;
                float distance = (target - root).magnitude, reach = BodyModel.Reach(limb);
                float tooFar = Mathf.Max(0f, distance - (planted ? reach : reach * 0.95f));
                float tooClose = Mathf.Max(0f, BodyModel.Fold(limb) - distance);
                cost += Tuning.reachWeight * (tooFar * tooFar + tooClose * tooClose);
                if (planted) probeContacts[count++] = MakeContact(i, hips);
            }
            if (count == 0) return cost;
            probe.CopyStateFrom(still);
            float residual = probe.Solve(probeContacts, count, hips + comOffset, Up, ProbeOuter, ProbeInner, true);
            for (int c = 0; c < count; c++)
            {
                float u = probe.Forces[c].magnitude / probeContacts[c].Capacity;
                cost += u * u;
            }
            return cost + Tuning.residualWeight * Mathf.Max(0f, residual - ProbeNoise);
        }

        Contact MakeContact(int limb, Vector3 hips)
        {
            HoldData h = holds[hold[limb]];
            Vector3 axis = h.Position - (hips + BodyModel.Root((Limb)limb));
            float q = GripQuality.Evaluate(h.Direction, h.Friction, limb < 2 ? axis : -axis);
            return new Contact { Position = h.Position, Direction = h.Direction, Friction = h.Friction, Capacity = h.Capacity * q };
        }

        /// <summary>Moves the hips until every planted limb reaches its hold.</summary>
        Vector3 ClampToReach(Vector3 hips)
        {
            for (int pass = 0; pass < 12; pass++)
            {
                bool moved = false;
                hips.z = Mathf.Clamp(hips.z, BodyModel.MinWallDistance, BodyModel.MaxWallDistance);
                for (int i = 0; i < 4; i++)
                {
                    if ((plantedMask & (1 << i)) == 0) continue;
                    Vector3 offset = hips + BodyModel.Root((Limb)i) - tips[i];
                    float distance = offset.magnitude, reach = BodyModel.Reach((Limb)i) - ReachMargin;
                    if (distance <= reach) continue;
                    hips -= offset * ((distance - reach) / distance);
                    moved = true;
                }
                if (!moved) break;
            }
            return hips;
        }

        // --- Body weight ---

        void MoveBody(in ClimberInput input, float dt)
        {
            float strain = 0f;
            for (int i = 0; i < 4; i++) strain = Mathf.Max(strain, use[i]);
            strain = Mathf.Clamp01(strain);
            float instability = Mathf.Clamp01(Mathf.Max(stillResidual, Wobble) / 0.1f);

            Vector3 target = plan - Up * Mathf.Min(Tuning.sag * strain * strain, SpareReach());
            if (activeLimb < 0 && Tuning.hipStick)
                target += new Vector3(input.Move.x, input.Move.y, 0f) * Tuning.hipRange;
            HipsTarget = ClampToReach(target);

            float response = Mathf.Lerp(Tuning.bodyResponse, Tuning.strainedResponse, strain);
            float damping = Mathf.Lerp(Tuning.damping, Tuning.unstableDamping, instability);
            Vector3 muscles = Vector3.ClampMagnitude(
                response * response * (HipsTarget - Hips) - 2f * damping * response * velocity, Tuning.maxAcceleration);
            // Whatever the holds do not provide pulls the body away, once it is more than the tolerance.
            Vector3 deficit = solver.ForceDeficit;
            deficit -= Vector3.ClampMagnitude(deficit, Tuning.residualTolerance);
            Vector3 acceleration = muscles - (missingForce + deficit) * Gravity;
            velocity += acceleration * dt;
            Vector3 free = Hips + velocity * dt;
            Vector3 next = ClampToReach(free);
            Vector3 stop = (next - free) / dt;  // straight limbs stop the body like a taut rope
            velocity += stop;
            Hips = next;

            // The holds have to give every push that moves the body, or it would float (document 02, section 4).
            // The jerk of a straightened limb is spread over a moment, because real limbs give a little.
            jolt += stop / Gravity;
            Vector3 joltNow = jolt * (1f - Mathf.Exp(-dt / JoltTime));
            jolt -= joltNow;
            push = muscles / Gravity + joltNow - missingForce;
            missingForce *= Mathf.Exp(-dt / Mathf.Max(Tuning.reactionTime, 1e-3f));

            // The torso lags behind the hips and turns when moments are not balanced.
            Vector3 swing = new Vector3(-acceleration.z * 1.2f, 0f, acceleration.x * 1.8f)
                            + solver.MomentError * 150f;
            Vector3 lean = new Vector3(0f, 0f, (tips[1].y - tips[0].y) * 12f);
            if (activeLimb == 0 || activeLimb == 1)
                lean.y = -((Limb)activeLimb).Side() * 10f;
            Vector3 torsoTarget = Vector3.ClampMagnitude((swing + lean) * Tuning.torsoSwing, 18f);
            float torsoDamping = Mathf.Lerp(0.8f, 0.35f, instability);
            torsoVelocity += (64f * (torsoTarget - torsoAngles) - 2f * torsoDamping * 8f * torsoVelocity) * dt;
            torsoAngles += torsoVelocity * dt;
        }

        /// <summary>How far the hips may sink from the plan before the moving limb loses its target.</summary>
        float SpareReach()
        {
            float spare = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if (states[i] == LimbState.Planted) continue;
                Vector3 target = states[i] == LimbState.Moving ? aim : holds[hold[i]].Position;
                float distance = (target - plan - BodyModel.Root((Limb)i)).magnitude;
                spare = Mathf.Min(spare, Mathf.Max(0f, BodyModel.Reach((Limb)i) * 0.97f - distance));
            }
            return spare;
        }

        void BuildPose(float dt)
        {
            for (int i = 0; i < 4; i++)
                if (states[i] != LimbState.Planted)
                    tips[i] = ClampToSphere(tips[i], Hips + BodyModel.Root((Limb)i), BodyModel.Reach((Limb)i) - ReachMargin);

            // Lean only as far as all limbs still reach.
            float amount = 1f;
            Quaternion torso = Quaternion.Euler(torsoAngles);
            for (int s = 0; s < 8 && !AllReach(torso); s++)
            {
                amount = s == 7 ? 0f : amount * 0.7f;
                torso = Quaternion.Euler(torsoAngles * amount);
            }
            Pose.Build(Hips, torso, tips);
            comOffset = Vector3.Lerp(comOffset, Pose.CenterOfMass - Hips, 1f - Mathf.Exp(-5f * dt));
        }

        bool AllReach(Quaternion torso)
        {
            for (int i = 0; i < 4; i++)
                if ((Hips + torso * BodyModel.Root((Limb)i) - tips[i]).magnitude > BodyModel.Reach((Limb)i) - 1e-4f) return false;
            return true;
        }

        // --- Brain 2: forces ---

        void SolveForces(bool warmStart)
        {
            int count = 0, mask = 0;
            for (int i = 0; i < 4; i++)
            {
                forces[i] = Vector3.zero;
                use[i] = 0f;
                if (states[i] != LimbState.Planted) continue;
                contacts[count] = MakeContact(i, Hips);
                quality[i] = contacts[count].Capacity / holds[hold[i]].Capacity;
                contactLimb[count++] = i;
                mask |= 1 << i;
            }
            if (count == 0) { Residual = Wobble = 1f; stillStrain = 0f; return; }

            // A solution for other limbs is a bad starting point.
            bool warm = warmStart && mask == solvedMask;
            solvedMask = mask;
            Residual = solver.Solve(contacts, count, Pose.CenterOfMass, Up + push, warm ? 3 : 10, warm ? 20 : 50, warm);
            for (int c = 0; c < count; c++)
            {
                int i = contactLimb[c];
                forces[i] = solver.Forces[c];
                use[i] = forces[i].magnitude / contacts[c].Capacity;
            }

            stillResidual = still.Solve(contacts, count, Pose.CenterOfMass, Up, warm ? 3 : 10, warm ? 20 : 50, warm);
            stillStrain = 0f;
            for (int c = 0; c < count; c++)
                stillStrain = Mathf.Max(stillStrain, still.Forces[c].magnitude / contacts[c].Capacity);
            probe.CopyStateFrom(still);
            wobbleSamples[wobbleIndex] = probe.Solve(contacts, count, Pose.CenterOfMass, Up - Pushes[wobbleIndex], 5, 25, true);
            wobbleIndex = (wobbleIndex + 1) % 4;
            Wobble = Mathf.Max(Mathf.Max(wobbleSamples[0], wobbleSamples[1]), Mathf.Max(wobbleSamples[2], wobbleSamples[3]));
        }
    }
}
