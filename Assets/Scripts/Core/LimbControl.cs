using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>Hands and feet: choosing a limb, steering it to a hold, taking the hold, hanging free.</summary>
    sealed class LimbControl
    {
        // A free limb swings like a pendulum of its length.
        const float HangFrequency = 5f, HangDamping = 0.25f, DropSpeed = 3f;
        // A straight limb bends slowly: close to its full length 1 cm less throws the knee by 5 cm.
        const float BendSpeed = 0.3f;
        // A hold that the limb cannot reach for this long is lost, because the body has dropped too far.
        const float PlaceLimit = 1f;
        // A body that rests on straight arms sinks a bit as soon as one of them lets go, and its hold is then out of reach.
        // The shoulder goes after it this far, and then pulls the body back this fast.
        const float Give = 0.03f, GiveSpeed = 0.5f, PullSpeed = 0.05f;
        // A fully stretched limb is exactly at its limit. Rounding must not decide whether it reaches its own hold.
        const float ReachRounding = 1e-4f;
        // A hand on its way passes its shoulder at this distance.
        const float HandPass = 0.28f;
        // Part of the full speed that is left to the tip of a folded limb, and to one that waits for its elbow.
        const float FoldedSpeed = 0.45f, WaitingSpeed = 0.05f;
        // The tip waits for a joint that is this far in its clearance from the wall, and for a wrist bent that much over its limit.
        const float Squeezed = 0.01f, Twisted = 6f;
        // A hand makes room for the other one in this time.
        const float AsideTime = 0.2f;
        // The magnet prefers a free hold to one that the other hand has. In radii of the magnet.
        const float SharedPenalty = 0.5f;
        // Speed of the hands in a jump, relative to the body (m/s).
        const float FlySpeed = 5f;

        readonly ClimberBody body;

        public int Candidate { get; private set; } = -1;
        public float CandidateQuality { get; private set; }
        public int OutOfReach { get; private set; } = -1;
        public int GrabCount { get; private set; }
        public Limb LastGrabbed { get; private set; }

        public LimbControl(ClimberBody body) => this.body = body;

        /// <summary>
        /// One limb at a time (concern C4): the next one waits until the one before holds. The player may press its button early,
        /// it starts on its own in the right moment. A limb that hangs free does not stop the others, or there would be no way back.
        /// </summary>
        public void Select(Limb? selected)
        {
            int next = selected.HasValue ? (int)selected.Value : -1;
            if (next == body.ActiveLimb) return;
            if (body.ActiveLimb >= 0) Release();
            if (OnTheWay(next)) return;
            if (next < 0) return;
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

        bool OnTheWay(int except)
        {
            foreach (LimbData limb in body.Limbs)
                if ((int)limb.Id != except && limb.State == LimbState.Placing) return true;
            return false;
        }

        void Release()
        {
            LimbData limb = body.Limbs[body.ActiveLimb];
            if (Candidate >= 0)
            {
                limb.Aside = body.IsShared(limb, Candidate) ? 1f : 0f;
                limb.Hold = Candidate;
            }
            limb.PlaceTime = 0f;
            if (limb.Hold >= 0) limb.State = LimbState.Placing;
            else LetGo(limb);
            body.ActiveLimb = -1;
            Candidate = OutOfReach = -1;
        }

        /// <summary>The limb has no hold any more and hangs, whether the player wanted it or not.</summary>
        public void LetGo(LimbData limb)
        {
            if (body.ActiveLimb == (int)limb.Id)
            {
                body.ActiveLimb = -1;
                Candidate = OutOfReach = -1;
            }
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
                StretchFor(limb, root, dt);
                float reach = limb.Reach - ClimberBody.ReachMargin;
                if (limb.State != LimbState.Moving && body.IsShared(limb, limb.Hold)) MakeRoom(limb, dt);
                if (limb.State == LimbState.Free) Hang(limb, dt);
                else if (limb.State == LimbState.Moving) Steer(limb, root, reach, stick, dt);
                else if (limb.State == LimbState.Placing) Place(limb, root, reach, dt);
            }
        }

        void StretchFor(LimbData limb, Vector3 root, float dt)
        {
            // A limb that is lifted again right away must still reach the hold that it comes from.
            if (limb.State == LimbState.Moving) return;
            bool taking = limb.State == LimbState.Placing;
            float missing = taking ? Vector3.Distance(body.GripPoint(limb, limb.Hold), root) - BodyModel.Reach(limb.Id) + 2f * ClimberBody.ReachMargin : 0f;
            limb.Stretch = Mathf.MoveTowards(limb.Stretch, Mathf.Clamp(missing, 0f, Give), (taking ? GiveSpeed : PullSpeed) * dt);
        }

        void MakeRoom(LimbData limb, float dt)
        {
            limb.Aside = Mathf.MoveTowards(limb.Aside, 1f, dt / AsideTime);
            if (limb.State == LimbState.Planted) limb.Tip = body.GripPoint(limb, limb.Hold);
        }

        /// <summary>BodyMotion then keeps the limb at its length, once it knows where the shoulder is.</summary>
        void Hang(LimbData limb, float dt)
        {
            limb.HangVelocity += (HangFrequency * HangFrequency * (body.HangPoint(limb) - limb.Tip)
                - 2f * HangDamping * HangFrequency * (limb.HangVelocity - body.Velocity)) * dt;
            limb.Tip += limb.HangVelocity * dt;
            float length = ClimberBody.HangReach(limb);
            limb.HangLength = Mathf.MoveTowards(limb.HangLength, length, (limb.HangLength > length ? BendSpeed : DropSpeed) * dt);
        }

        /// <summary>In a fall nothing pulls the limbs down relative to the body, so they stay where they were.</summary>
        public void Trail(float dt)
        {
            foreach (LimbData limb in body.Limbs) Trail(limb, dt);
        }

        void Trail(LimbData limb, float dt)
        {
            limb.HangVelocity -= (body.Up * BodyMotion.Gravity + 2f * HangDamping * HangFrequency * (limb.HangVelocity - body.Velocity)) * dt;
            limb.Tip += limb.HangVelocity * dt;
        }

        /// <summary>A hand leaves its hold for another one that it can take only in the air.</summary>
        public void SendTo(LimbData hand, int hold, bool shared)
        {
            hand.Hold = hold;
            hand.State = LimbState.Placing;
            hand.PlaceTime = 0f;
            hand.Aside = shared ? 1f : 0f;
        }

        /// <summary>In a jump the hands go up to their holds, faster than when climbing, and the feet trail behind the body.</summary>
        /// <param name="take">Only a body in the air takes a hold. During the push the hand waits at it.</param>
        public void Fly(float dt, bool take)
        {
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.State == LimbState.Free) Trail(limb, dt);
                if (limb.State != LimbState.Placing) continue;
                Vector3 root = body.Hips + body.Root(limb), target = body.GripPoint(limb, limb.Hold);
                Vector3 tip = ClimberBody.ClampToSphere(target, root, limb.Reach - ClimberBody.ReachMargin);
                limb.Tip = Vector3.MoveTowards(limb.Tip + body.Velocity * dt, tip, FlySpeed * dt);
                if (take && (limb.Tip - target).sqrMagnitude <= 1e-6f) Take(limb, target);
            }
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
            body.Aimed = meant >= 0 && (body.GripPoint(limb, meant) - body.Aim).magnitude <= tuning.magnetRadius ? meant : -1;
            body.Goal = body.Aimed >= 0 ? body.GripPoint(limb, body.Aimed) : body.Aim;

            Vector3 tip = reachable;
            if (Candidate >= 0) tip = Vector3.Lerp(reachable, body.GripPoint(limb, Candidate), 0.35f);
            tip.z = ClimberBody.Hover;
            if (limb.Id.IsHand()) tip.z += ClimberBody.HandLift * Mathf.InverseLerp(0.45f, 0.3f, Vector3.Distance(tip, root));
            tip = ClimberBody.ClampToSphere(PastTheJoint(limb.Id, tip, root), root, reach);
            limb.Tip = Vector3.MoveTowards(limb.Tip, tip, Speed(limb, root) * dt);
        }

        void Place(LimbData limb, Vector3 root, float reach, float dt)
        {
            Vector3 target = body.GripPoint(limb, limb.Hold);
            limb.Tip = Vector3.MoveTowards(limb.Tip, ClimberBody.ClampToSphere(target, root, reach), Speed(limb, root) * dt);
            if ((limb.Tip - target).sqrMagnitude > 1e-6f)
            {
                limb.PlaceTime += dt;
                if (limb.PlaceTime >= PlaceLimit) LetGo(limb);
                return;
            }
            Take(limb, target);
        }

        void Take(LimbData limb, Vector3 target)
        {
            limb.Tip = target;
            limb.State = LimbState.Planted;
            limb.Grip = body.Tuning.gripStart;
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
                if (!hold.IsFor(limb.Id) || IsTaken(h, limb)) continue;
                Vector3 point = body.GripPoint(limb, h), axis = point - root;
                float distance = (point - body.Aim).magnitude;
                bool inReach = axis.magnitude <= limb.Reach - ClimberBody.ReachMargin + ReachRounding;
                if (inReach) distance = Mathf.Min(distance, (point - reachable).magnitude);
                if (distance > magnet) continue;
                float grip = GripQuality.Evaluate(hold.DirectionFor(limb.Id), hold.Friction, hand ? axis : -axis);
                float score = distance / magnet - 0.3f * grip + (body.IsShared(limb, h) ? SharedPenalty : 0f);
                if (inReach)
                {
                    if (score < best) { best = score; Candidate = h; CandidateQuality = grip; }
                }
                else if (score < bestFar) { bestFar = score; OutOfReach = h; }
            }
            if (Candidate >= 0) OutOfReach = -1;
        }

        /// <summary>One limb on one hold, only two hands share a wide one. A foot next to a hand would stand on its fingers.</summary>
        bool IsTaken(int hold, LimbData by)
        {
            foreach (LimbData limb in body.Limbs)
                if (limb != by && limb.Hold == hold && !(body.Holds[hold].TwoHands && limb.Id.IsHand() && by.Id.IsHand())) return true;
            return false;
        }

        // A foot lifted past the hip goes around it on its own side, because no leg can fold much closer than it rests.
        // A hand does the same with its shoulder. Straight in front of it the elbow would turn to the wrong side and stay there.
        static Vector3 PastTheJoint(Limb limb, Vector3 point, Vector3 root)
        {
            Vector3 from = point - root;
            float fold = Passing(limb), aside = Mathf.Sqrt(Mathf.Max(0f, fold * fold - from.y * from.y - from.z * from.z));
            if (Mathf.Abs(from.x) < aside) point.x = root.x + limb.Side() * aside;
            return point;
        }

        /// <summary>
        /// Right next to the shoulder or the hip a small way of the tip throws the elbow or the knee far, so there it goes slower.
        /// When the joint still does not keep up, because the wall is in its way, the tip almost waits for it.
        /// </summary>
        float Speed(LimbData limb, Vector3 root)
        {
            float around = Passing(limb.Id), spread = Mathf.InverseLerp(around, 1.3f * around, Vector3.Distance(limb.Tip, root));
            SkeletonPose pose = body.Pose;
            int i = (int)limb.Id;
            float free = Mathf.InverseLerp(BodyModel.JointClearance - Squeezed, BodyModel.JointClearance - 0.002f, pose.Middle[i].z);
            if (limb.Id.IsHand())
            {
                float wrist = Vector3.Angle(pose.End[i] - pose.Middle[i], pose.Tip[i] - pose.End[i]) - BodyModel.MaxWristBend;
                free = Mathf.Min(free, Mathf.InverseLerp(Twisted, 1f, wrist));
            }
            return body.Tuning.placeSpeed * Mathf.Lerp(FoldedSpeed, 1f, spread) * Mathf.Lerp(WaitingSpeed, 1f, free);
        }

        static float Passing(Limb limb) => limb.IsHand() ? HandPass : 0.9f * BodyModel.LegFold;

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
