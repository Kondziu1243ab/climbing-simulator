using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>Hands and feet: choosing a limb, steering it to a hold, taking the hold, hanging free.</summary>
    sealed class LimbControl
    {
        // A free limb swings like a pendulum of its length.
        const float HangFrequency = 5f, HangDamping = 0.25f, DropSpeed = 3f;
        // A hold that the limb cannot reach for this long is lost, because the body has dropped too far.
        const float PlaceLimit = 1f;
        // A fully stretched limb is exactly at its limit. Rounding must not decide whether it reaches its own hold.
        const float ReachRounding = 1e-4f;

        readonly ClimberBody body;

        public int Candidate { get; private set; } = -1;
        public float CandidateQuality { get; private set; }
        public int OutOfReach { get; private set; } = -1;
        public int GrabCount { get; private set; }
        public Limb LastGrabbed { get; private set; }

        public LimbControl(ClimberBody body) => this.body = body;

        public void Select(Limb? selected)
        {
            int next = selected.HasValue ? (int)selected.Value : -1;
            if (next == body.ActiveLimb) return;
            if (body.ActiveLimb >= 0) Release();
            // The last grip stays: falling comes in plan 3.5.
            if (next < 0 || (body.PlantedMask & ~(1 << next)) == 0) return;
            LimbData limb = body.Limbs[next];
            body.ActiveLimb = next;
            body.Aim = limb.Tip;
            body.Aim.z = 0f;
            body.Goal = body.Aim;
            body.Aimed = -1;
            // The others need a moment to take over this load, so the body drops and swings.
            if (limb.State == LimbState.Planted) body.MissingForce += limb.Force;
            limb.State = LimbState.Moving;
        }

        void Release()
        {
            LimbData limb = body.Limbs[body.ActiveLimb];
            if (Candidate >= 0) limb.Hold = Candidate;
            limb.PlaceTime = 0f;
            if (limb.Hold >= 0) limb.State = LimbState.Placing;
            else LetGo(limb);
            body.ActiveLimb = -1;
            Candidate = OutOfReach = -1;
        }

        void LetGo(LimbData limb)
        {
            limb.Hold = -1;
            limb.State = LimbState.Free;
            limb.HangVelocity = body.Velocity;
            limb.HangLength = Vector3.Distance(limb.Tip, body.Pose.Root[(int)limb.Id]);
        }

        public void Move(Vector2 stick, float dt)
        {
            foreach (LimbData limb in body.Limbs)
            {
                Vector3 root = body.Hips + body.Root(limb);
                float reach = limb.Reach - ClimberBody.ReachMargin;
                if (limb.State == LimbState.Free) Hang(limb, dt);
                else if (limb.State == LimbState.Moving) Steer(limb, root, reach, stick, dt);
                else if (limb.State == LimbState.Placing) Place(limb, root, reach, dt);
            }
        }

        /// <summary>BodyMotion then keeps the limb at its length, once it knows where the shoulder is.</summary>
        void Hang(LimbData limb, float dt)
        {
            limb.HangVelocity += (HangFrequency * HangFrequency * (body.HangPoint(limb) - limb.Tip)
                - 2f * HangDamping * HangFrequency * (limb.HangVelocity - body.Velocity)) * dt;
            limb.Tip += limb.HangVelocity * dt;
            limb.HangLength = Mathf.MoveTowards(limb.HangLength, ClimberBody.HangReach(limb), DropSpeed * dt);
        }

        void Steer(LimbData limb, Vector3 root, float reach, Vector2 stick, float dt)
        {
            ClimberTuning tuning = body.Tuning;
            body.Aim += new Vector3(stick.x, stick.y, 0f) * (tuning.limbSpeed * dt);
            Vector3 reachable = ClampToWallCircle(body.Aim, root, reach);
            float lead = stick.sqrMagnitude > 0.01f ? tuning.aimLead : 0f;
            Vector3 ahead = body.Aim - reachable;
            // The lead shrinks smoothly once the stick is let go.
            float allowed = lead > 0f ? lead : Mathf.Max(0f, ahead.magnitude - 1.5f * dt);
            body.Aim = reachable + Vector3.ClampMagnitude(ahead, allowed);
            FindCandidate(limb, root, reachable);
            // The magnet works for the body as well. Otherwise it stops with the aim, a few centimetres short of the hold.
            // An aim that has run ahead of the hold means that the player wants to go on.
            int meant = Candidate >= 0 ? Candidate : OutOfReach;
            body.Aimed = meant >= 0 && (body.Holds[meant].Position - body.Aim).magnitude <= tuning.magnetRadius ? meant : -1;
            body.Goal = body.Aimed >= 0 ? body.Holds[body.Aimed].Position : body.Aim;

            Vector3 tip = reachable;
            if (Candidate >= 0) tip = Vector3.Lerp(reachable, body.Holds[Candidate].Position, 0.35f);
            tip.z = ClimberBody.Hover;
            tip = ClimberBody.ClampToSphere(PastTheJoint(limb.Id, tip, root), root, reach);
            limb.Tip = Vector3.MoveTowards(limb.Tip, tip, tuning.placeSpeed * dt);
        }

        void Place(LimbData limb, Vector3 root, float reach, float dt)
        {
            Vector3 target = body.Holds[limb.Hold].Position;
            limb.Tip = Vector3.MoveTowards(limb.Tip, ClimberBody.ClampToSphere(target, root, reach), body.Tuning.placeSpeed * dt);
            if ((limb.Tip - target).sqrMagnitude > 1e-6f)
            {
                limb.PlaceTime += dt;
                if (limb.PlaceTime >= PlaceLimit) LetGo(limb);
                return;
            }
            limb.Tip = target;
            limb.State = LimbState.Planted;
            LastGrabbed = limb.Id;
            GrabCount++;
        }

        // The aim may run ahead of a stretched limb, so a hold next to the limb itself counts as well.
        void FindCandidate(LimbData limb, Vector3 root, Vector3 reachable)
        {
            Candidate = OutOfReach = -1;
            bool hand = limb.Id.IsHand();
            float magnet = body.Tuning.magnetRadius, best = float.MaxValue, bestFar = float.MaxValue;
            for (int h = 0; h < body.Holds.Count; h++)
            {
                HoldData hold = body.Holds[h];
                if (hold.ForHands != hand || IsTaken(h, limb)) continue;
                float distance = (hold.Position - body.Aim).magnitude;
                Vector3 axis = hold.Position - root;
                bool inReach = axis.magnitude <= limb.Reach - ClimberBody.ReachMargin + ReachRounding;
                if (inReach) distance = Mathf.Min(distance, (hold.Position - reachable).magnitude);
                if (distance > magnet) continue;
                float grip = GripQuality.Evaluate(hold.Direction, hold.Friction, hand ? axis : -axis);
                float score = distance / magnet - 0.3f * grip;
                if (inReach)
                {
                    if (score < best) { best = score; Candidate = h; CandidateQuality = grip; }
                }
                else if (score < bestFar) { bestFar = score; OutOfReach = h; }
            }
            if (Candidate >= 0) OutOfReach = -1;
        }

        bool IsTaken(int hold, LimbData except)
        {
            foreach (LimbData limb in body.Limbs)
                if (limb != except && limb.Hold == hold) return true;
            return false;
        }

        // A foot lifted past the hip goes around it on its own side, because no leg can fold much closer than it rests.
        static Vector3 PastTheJoint(Limb limb, Vector3 point, Vector3 root)
        {
            Vector3 from = point - root;
            float fold = 0.9f * BodyModel.Fold(limb), aside = Mathf.Sqrt(Mathf.Max(0f, fold * fold - from.y * from.y - from.z * from.z));
            if (Mathf.Abs(from.x) < aside) point.x = root.x + limb.Side() * aside;
            return point;
        }

        // Keeps a point on the wall within reach by moving it in the plane of the wall.
        static Vector3 ClampToWallCircle(Vector3 point, Vector3 center, float radius)
        {
            var middle = new Vector3(center.x, center.y, point.z);
            float depth = center.z - point.z;
            float inWall = Mathf.Sqrt(Mathf.Max(0f, radius * radius - depth * depth));
            return middle + Vector3.ClampMagnitude(point - middle, inWall);
        }
    }
}
