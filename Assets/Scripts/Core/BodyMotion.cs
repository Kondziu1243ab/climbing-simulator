using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>The weight of the body: how the hips follow the plan, sag and swing, how the torso leans and the body turns.</summary>
    sealed class BodyMotion
    {
        public const float Gravity = 9.81f;
        // Height of the hips of a body that lies on the ground.
        const float Lying = 0.3f;
        const float JoltTime = 0.05f, PushTime = 0.03f;
        const float TurnFrequency = 6f, CrouchResponse = 12f;
        public const float MaxTurn = 60f;

        readonly ClimberBody body;
        readonly HipPlanner planner;
        readonly Balance balance;
        readonly Vector3[] tips = new Vector3[4], grips = { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        Vector3 jolt, torsoAngles, torsoVelocity;
        float turnVelocity, pushStrength = 1f;

        public Vector3 HipsTarget { get; private set; }
        /// <summary>Degrees around the long axis. Below zero the right side leaves the wall.</summary>
        public float Turn { get; private set; }
        /// <summary>What the holds have to give on top of the weight, because the body is being moved.</summary>
        public Vector3 Push { get; private set; }

        public BodyMotion(ClimberBody body, HipPlanner planner, Balance balance)
        {
            this.body = body;
            this.planner = planner;
            this.balance = balance;
        }

        /// <summary>Puts a new body, or one that comes back after a fall, straight into the planned place.</summary>
        public void Settle()
        {
            SetTurn(0f);
            turnVelocity = 0f;
            pushStrength = 1f;
            jolt = torsoAngles = torsoVelocity = Push = Vector3.zero;
            body.Hips = HipsTarget = planner.Plan;
            foreach (LimbData limb in body.Limbs)
                if (limb.State == LimbState.Free)
                {
                    limb.Tip = body.HangPoint(limb);
                    limb.HangLength = ClimberBody.HangReach(limb);
                }
            BuildSkeleton(body.Rotation, float.PositiveInfinity);
            body.ComOffset = body.Pose.CenterOfMass - body.Hips;
        }

        public void Move(in ClimberInput input, float dt)
        {
            ClimberTuning tuning = body.Tuning;
            float strain = 0f;
            foreach (LimbData limb in body.Limbs) strain = Mathf.Max(strain, limb.Use);
            strain = Mathf.Clamp01(strain);
            float instability = Mathf.Clamp01(Mathf.Max(balance.StillResidual, balance.Wobble) / 0.1f);
            TurnBody(instability, dt);

            Vector3 target = planner.Plan - body.Up * Mathf.Min(tuning.sag * strain * strain, SpareReach());
            if (body.ActiveLimb < 0 && !input.Selected.HasValue && tuning.hipStick)
                target += new Vector3(input.Move.x, input.Move.y, 0f) * tuning.hipRange;
            foreach (LimbData limb in body.Limbs)
                if (limb.State == LimbState.Placing) target = StayWithTheHold(limb, target);
            HipsTarget = body.ClampToReach(target);

            Drive(Mathf.Lerp(tuning.bodyResponse, tuning.strainedResponse, strain), Mathf.Lerp(tuning.damping, tuning.unstableDamping, instability),
                tuning.maxAcceleration, instability, dt);
        }

        /// <summary>Down for a jump. Faster than usual, because the weight helps.</summary>
        public void Crouch(Vector3 place, float dt)
        {
            float instability = Mathf.Clamp01(Mathf.Max(balance.StillResidual, balance.Wobble) / 0.1f);
            TurnBody(instability, dt, true);
            HipsTarget = body.ClampToReach(place);
            Drive(CrouchResponse, 1f, body.Tuning.crouchAcceleration, instability, dt);
        }

        /// <summary>The push and the flight of a jump: Leap decides how the body moves.</summary>
        /// <param name="acceleration">With gravity, m/s².</param>
        public void Carry(Vector3 acceleration, float dt)
        {
            TurnBody(0f, dt, true);
            body.MissingForce = Vector3.zero;
            body.Velocity += acceleration * dt;
            Vector3 free = body.Hips + body.Velocity * dt;
            HipsTarget = body.Hips = body.ClampToReach(free);
            Vector3 stop = (body.Hips - free) / dt;
            body.Velocity += stop;
            Push = acceleration / Gravity + JoltNow(stop, dt);
            SwingTorso(Vector3.zero, 0f, dt);
        }

        /// <summary>The spring that brings the hips to their target, and everything that disturbs it.</summary>
        void Drive(float response, float damping, float strongest, float instability, float dt)
        {
            ClimberTuning tuning = body.Tuning;
            // The body moves only as hard as its holds can take, or it would throw itself off.
            float pushed = Mathf.Max(0f, balance.Residual - balance.StillResidual);
            pushStrength = Mathf.Lerp(pushStrength, Mathf.Clamp(1f - pushed / tuning.pushLimit, 0.1f, 1f), 1f - Mathf.Exp(-dt / PushTime));
            Vector3 muscles = Vector3.ClampMagnitude(
                response * response * (HipsTarget - body.Hips) - 2f * damping * response * body.Velocity, strongest * pushStrength);
            if (body.PlantedMask == 0) muscles = Vector3.zero;      // nothing to push against
            // Whatever the holds do not provide pulls the body away, once it is more than the tolerance.
            Vector3 deficit = balance.ForceDeficit;
            deficit -= Vector3.ClampMagnitude(deficit, tuning.residualTolerance);
            Vector3 acceleration = muscles - (body.MissingForce + deficit) * Gravity;
            body.Velocity += acceleration * dt;
            Vector3 free = body.Hips + body.Velocity * dt;
            Vector3 next = body.ClampToReach(free);
            Vector3 stop = (next - free) / dt;  // straight limbs stop the body like a taut rope
            body.Velocity += stop;
            body.Hips = next;

            // The holds have to give every push that moves the body, or it would float (document 02, section 4).
            Push = muscles / Gravity + JoltNow(stop, dt) - body.MissingForce;
            body.MissingForce *= Mathf.Exp(-dt / Mathf.Max(tuning.reactionTime, 1e-3f));

            SwingTorso(acceleration, instability, dt);
        }

        /// <summary>The jerk of a straightened limb is spread over a moment, because real limbs give a little.</summary>
        Vector3 JoltNow(Vector3 stop, float dt)
        {
            jolt += stop / Gravity;
            Vector3 now = jolt * (1f - Mathf.Exp(-dt / JoltTime));
            jolt -= now;
            return now;
        }

        /// <summary>
        /// Nothing but the rope holds the body. A simple fall down to the ground, for tests and tools without a scene. In the game ClimberRagdoll moves the body from here on.
        /// </summary>
        /// <param name="stop">Height at which the hips hang on the rope.</param>
        public void Fall(float dt, float stop)
        {
            float pull = Rope.Tension(stop + Rope.Give - Vector3.Dot(body.Hips, body.Up), -Vector3.Dot(body.Velocity, body.Up));
            body.Velocity += body.Up * ((pull - 1f) * Gravity * dt);
            body.Hips += body.Velocity * dt;
            // The rope keeps it in front of the wall. Nothing else would stop a body that drifts away.
            body.Hips.z = Mathf.Clamp(body.Hips.z, BodyModel.MinWallDistance, BodyModel.MaxWallDistance);
            float under = Lying - Vector3.Dot(body.Hips, body.Up);
            if (under <= 0f) return;
            body.Hips += body.Up * under;
            body.Velocity = Vector3.zero;
        }

        /// <summary>
        /// The way to a better place may lead away from a hold that the limb is just taking. The body first lets it take the hold.
        /// </summary>
        Vector3 StayWithTheHold(LimbData limb, Vector3 target)
        {
            Vector3 offset = body.Hips + body.Root(limb) - body.Target(limb);
            float distance = offset.magnitude, reach = limb.Reach * 0.95f;
            return distance <= reach ? target : body.Hips - offset * ((distance - reach) / distance);
        }

        /// <summary>The torso lags behind the hips and leans when moments are not balanced.</summary>
        void SwingTorso(Vector3 acceleration, float instability, float dt)
        {
            LimbData[] limbs = body.Limbs;
            Vector3 moment = balance.MomentError * 150f;
            Vector3 swing = new Vector3(moment.x - acceleration.z * 1.2f, 0f, moment.z + acceleration.x * 1.8f);
            Vector3 lean = new Vector3(0f, 0f, body.HandsHeld ? (limbs[1].Tip.y - limbs[0].Tip.y) * 12f : 0f);
            // A hand that reaches far brings its shoulder and hip closer to the wall.
            if (body.ActiveLimb == 0 || body.ActiveLimb == 1)
            {
                LimbData hand = limbs[body.ActiveLimb];
                lean.y = hand.Id.Side() * body.Tuning.reachTurn
                    * Mathf.InverseLerp(0.8f, 1f, (body.Aim - body.Hips - body.Root(hand)).magnitude / BodyModel.ArmReach);
            }
            Vector3 target = Vector3.ClampMagnitude((swing + lean) * body.Tuning.torsoSwing, 18f);
            float damping = Mathf.Lerp(0.8f, 0.35f, instability);
            torsoVelocity += (64f * (target - torsoAngles) - 2f * damping * 8f * torsoVelocity) * dt;
            torsoAngles += torsoVelocity * dt;
        }

        /// <summary>
        /// The barn door: a moment around the long axis that no hold can stop turns the whole body.
        /// </summary>
        /// <param name="jumps">Then the body faces the wall, so that both hands get equally far.</param>
        void TurnBody(float instability, float dt, bool jumps = false)
        {
            // At rest: a jerk of a quick move must not turn the body.
            float moment = balance.Still.MomentError.y, excess = Mathf.Max(0f, Mathf.Abs(moment) - body.Tuning.residualTolerance);
            float target = jumps ? 0f : Mathf.Sign(moment) * Mathf.Min(excess * body.Tuning.turnGain, MaxTurn);
            float damping = Mathf.Lerp(0.9f, 0.4f, instability), before = Turn;
            turnVelocity += (TurnFrequency * TurnFrequency * (target - Turn) - 2f * damping * TurnFrequency * turnVelocity) * dt;
            SetTurn(Turn + turnVelocity * dt);
            // The limbs that hold on may be too short for a bigger turn.
            Vector3 hips = body.ClampToReach(body.Hips);
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.State != LimbState.Planted) continue;
                if ((hips + body.Root(limb) - limb.Tip).magnitude <= limb.Reach - ClimberBody.ReachMargin / 2f) continue;
                SetTurn(before);
                turnVelocity = 0f;
                return;
            }
        }

        void SetTurn(float degrees)
        {
            Turn = degrees;
            body.Rotation = Quaternion.Euler(0f, degrees, 0f);
        }

        /// <summary>How far the hips may sink from the plan before the moving limb loses its target.</summary>
        float SpareReach()
        {
            float spare = float.MaxValue;
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.State == LimbState.Planted || limb.State == LimbState.Free) continue;
                float distance = (body.Target(limb) - planner.Plan - body.Root(limb)).magnitude;
                spare = Mathf.Min(spare, Mathf.Max(0f, limb.Reach * 0.97f - distance));
            }
            return spare;
        }

        public void BuildPose(float dt)
        {
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.State == LimbState.Planted) continue;
                limb.Tip = ClimberBody.ClampToSphere(limb.Tip, body.Hips + body.Root(limb), limb.Reach - ClimberBody.ReachMargin);
                if (limb.State == LimbState.Free) limb.Tip.z = Mathf.Max(limb.Tip.z, Mathf.Min(ClimberBody.Hover, body.Hips.z));
            }

            // Lean only as far as all limbs still reach.
            Quaternion Leaning(float part) => Quaternion.Euler(torsoAngles * part) * body.Rotation;
            float amount = 1f;
            if (!AllReach(Leaning(1f)))
            {
                float high = 1f;
                amount = 0f;
                for (int s = 0; s < 8; s++)
                {
                    float middle = (amount + high) / 2f;
                    if (AllReach(Leaning(middle))) amount = middle; else high = middle;
                }
            }
            Quaternion torso = Leaning(amount);
            foreach (LimbData limb in body.Limbs)
                if (limb.State == LimbState.Free) KeepLength(limb, torso, dt);
            BuildSkeleton(torso, dt);
            body.ComOffset = Vector3.Lerp(body.ComOffset, body.Pose.CenterOfMass - body.Hips, 1f - Mathf.Exp(-5f * dt));
        }

        /// <summary>A free limb swings like a pendulum. If its length changed on the way, the elbow would bend and straighten all the time.</summary>
        void KeepLength(LimbData limb, Quaternion torso, float dt)
        {
            Vector3 root = body.Hips + torso * BodyModel.Root(limb.Id), before = limb.Tip;
            limb.Tip = root + (before - root).normalized * limb.HangLength;
            limb.HangVelocity += (limb.Tip - before) / dt;
        }

        void BuildSkeleton(Quaternion torso, float dt)
        {
            for (int i = 0; i < 4; i++)
            {
                tips[i] = body.Limbs[i].Tip;
                grips[i] = Vector3.MoveTowards(grips[i], GripOf(body.Limbs[i]), SkeletonPose.GripSpeed * dt);
            }
            body.Pose.Build(body.Hips, body.Rotation, torso, tips, grips, dt);
        }

        /// <summary>
        /// Which way the hold of a limb pushes. A hand hooks every hold that is cut in the same way, only one that slopes away from the wall is different.
        /// It closes around a squeezed block from the front, so there it lies as on a slope.
        /// Without a hold the limb is ready for an ordinary one.
        /// </summary>
        Vector3 GripOf(LimbData limb)
        {
            int hold = body.NextHold(limb);
            if (limb.State == LimbState.Free || hold < 0) return Vector3.up;
            Vector3 way = body.Holds[hold].DirectionFor(limb.Id);
            if (limb.Id.IsHand()) way.z = body.Holds[hold].Squeezed ? SkeletonPose.PalmSlope : Mathf.Max(0f, way.z);
            return way.magnitude < 0.1f ? Vector3.up : way.normalized;
        }

        bool AllReach(Quaternion torso)
        {
            foreach (LimbData limb in body.Limbs)
                if (limb.State != LimbState.Free && (body.Hips + torso * BodyModel.Root(limb.Id) - limb.Tip).magnitude > limb.Reach - 1e-4f) return false;
            return true;
        }
    }
}
