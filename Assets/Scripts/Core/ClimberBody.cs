using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>Everything the simulation knows about one arm or leg.</summary>
    sealed class LimbData
    {
        public readonly Limb Id;
        public LimbState State;
        /// <summary>Hold that is taken or was taken last, or -1.</summary>
        public int Hold;
        public Vector3 Tip, HangVelocity;
        /// <summary>Distance from the shoulder or the hip to the tip of a free limb.</summary>
        public float HangLength;
        /// <summary>From 0 in the middle of the hold to 1 at the side of this hand, which makes room for the other one. A hand that has moved aside stays there.</summary>
        public float Aside;
        /// <summary>Time spent on the way to a chosen hold.</summary>
        public float PlaceTime;
        /// <summary>From 1 (rested) to 0 (empty).</summary>
        public float Energy = 1f;
        /// <summary>Part of the strength that a hold taken a moment ago already gives. Grows to 1.</summary>
        public float Grip = 1f;

        /// <summary>How much further than its length the limb reaches now, because the shoulder or the hip goes after it.</summary>
        public float Stretch;

        // Result of the last force solution.
        public Vector3 Force;
        public float Quality, Use;
        /// <summary>The same for the thigh of a leg alone. Use is the larger of the two links. 0 for hands.</summary>
        public float MuscleUse;
        /// <summary>How close the force is to the edge of friction. At 1 the limb is about to slip.</summary>
        public float Slip;

        public LimbData(Limb id) => Id = id;

        public float Reach => BodyModel.Reach(Id) + Stretch;
    }

    /// <summary>
    /// State shared by the parts of the simulation, and the geometry of a body that hangs on its holds.
    /// LimbControl moves the limbs, HipPlanner chooses a place for the hips, BodyMotion moves the weight, Balance solves the forces.
    /// </summary>
    sealed class ClimberBody
    {
        public const float Hover = 0.05f, ReachMargin = 0.002f;
        /// <summary>A hand that passes next to its shoulder comes off the wall this much more. Without it the folded arm drives its elbow into the wall.</summary>
        public const float HandLift = 0.05f;
        const float HangLength = 0.93f;  // a free limb hangs almost straight
        /// <summary>The strongest push of one leaning foot against the wall (BW), and how far a leg brings its foot to the wall from where it would hang.</summary>
        const float LeanCapacity = 0.5f, LeanReach = 0.5f;
        // Distance of the tip from its place at the wall where the foot leans fully, and where it does not touch the wall any more.
        const float Leaning = 0.03f, OffTheWall = 0.1f;
        // Half of the distance between two hands on one hold.
        const float HandRoom = 0.04f;

        public readonly IReadOnlyList<HoldData> Holds;
        public readonly Vector3 Up;
        public readonly ClimberTuning Tuning;
        public readonly SkeletonPose Pose = new SkeletonPose();
        public readonly LimbData[] Limbs = new LimbData[4];

        public Vector3 Hips, Velocity;
        /// <summary>Turn of the whole body around its long axis.</summary>
        public Quaternion Rotation = Quaternion.identity;
        /// <summary>Centre of mass relative to the hips.</summary>
        public Vector3 ComOffset = new Vector3(0f, BodyModel.SimpleComHeight, 0f);
        /// <summary>Limb whose button is held, or -1, and the point it is steered to.</summary>
        public int ActiveLimb = -1;
        public Vector3 Aim;
        /// <summary>What the body goes to: the hold under the aim, even if the limb cannot reach it yet, or else the aim.</summary>
        public Vector3 Goal;
        /// <summary>The hold under the aim, or -1.</summary>
        public int Aimed = -1;
        /// <summary>Load of limbs that have just let go and that the others have not taken over yet.</summary>
        public Vector3 MissingForce;

        public ClimberBody(IReadOnlyList<HoldData> holds, Vector3 up, ClimberTuning tuning)
        {
            Holds = holds;
            Up = up;
            Tuning = tuning;
            for (int i = 0; i < 4; i++) Limbs[i] = new LimbData((Limb)i);
        }

        /// <summary>Puts every limb firmly on its hold. -1 for one that holds nothing. The hips have to be there already.</summary>
        public void StandOn(int[] holds)
        {
            ActiveLimb = -1;
            Velocity = MissingForce = Vector3.zero;
            // All holds first, because two hands may share one.
            foreach (LimbData limb in Limbs)
            {
                limb.Hold = holds[(int)limb.Id];
                limb.State = limb.Hold < 0 ? LimbState.Free : LimbState.Planted;
                limb.HangVelocity = Vector3.zero;
                limb.Stretch = 0f;
                limb.Grip = 1f;
            }
            foreach (LimbData limb in Limbs)
            {
                if (limb.Hold < 0) continue;
                limb.Aside = IsShared(limb, limb.Hold) ? 1f : 0f;
                limb.Tip = GripPoint(limb, limb.Hold);
            }
        }

        /// <summary>One bit for every limb that holds on.</summary>
        public int PlantedMask
        {
            get
            {
                int mask = 0;
                for (int i = 0; i < 4; i++)
                    if (Limbs[i].State == LimbState.Planted) mask |= 1 << i;
                return mask;
            }
        }

        /// <summary>The same with two more bits for the feet that lean against the wall: everything that holds the body in its place.</summary>
        public int ContactMask
        {
            get
            {
                int mask = PlantedMask;
                for (int i = 2; i < 4; i++)
                    if (Leans(Limbs[i], Limbs[i].Tip, out _)) mask |= 1 << (i + 2);
                return mask;
            }
        }

        /// <summary>
        /// Somebody who hangs only on the hands puts the feet against the wall, or the wall would come to the face: the weight is in front of the hands.
        /// With a foot on a hold the other one hangs loose.
        /// </summary>
        public bool HangsOnHands => (PlantedMask & 0b0011) != 0 && (PlantedMask & 0b1100) == 0;

        /// <summary>The wall only pushes a leaning foot away. There is no friction, so it carries no weight: feet stand only on marked holds.</summary>
        public bool Leans(LimbData limb, Vector3 tip, out Contact wall)
        {
            wall = default;
            if (limb.State != LimbState.Free || limb.Id.IsHand() || !HangsOnHands) return false;
            float near = Mathf.InverseLerp(Hover + OffTheWall, Hover + Leaning, tip.z);
            if (near < 0.1f) return false;
            wall = WallAt(tip);
            wall.Capacity *= near;
            return true;
        }

        public static Contact WallAt(Vector3 foot) =>
            new Contact { Position = new Vector3(foot.x, foot.y, 0f), Direction = Vector3.forward, Capacity = LeanCapacity };

        public bool HandsPlanted => Limbs[0].State == LimbState.Planted && Limbs[1].State == LimbState.Planted;

        public bool HandsHeld => Limbs[0].State != LimbState.Free && Limbs[1].State != LimbState.Free;

        /// <summary>The hold that a limb has or is about to have, or -1.</summary>
        public int NextHold(LimbData limb) => limb.State == LimbState.Moving ? Aimed : limb.Hold;

        /// <summary>Shoulder or hip joint relative to the hips, turned with the body, with an upright torso.</summary>
        public Vector3 Root(LimbData limb) => Rotation * BodyModel.Root(limb.Id);

        /// <summary>Where a limb that is not free belongs: at its goal or on its hold.</summary>
        public Vector3 Target(LimbData limb) => limb.State == LimbState.Moving ? Goal : GripPoint(limb, limb.Hold);

        /// <summary>The other hand has this hold too. Then there is room only at the sides.</summary>
        public bool IsShared(LimbData limb, int hold)
        {
            if (hold < 0 || !limb.Id.IsHand() || !Holds[hold].TwoHands) return false;
            LimbData other = Limbs[1 - (int)limb.Id];
            return other.Hold == hold && other.State != LimbState.Moving;
        }

        /// <summary>Where on the hold this limb is or would be.</summary>
        public Vector3 GripPoint(LimbData limb, int hold)
        {
            bool here = limb.Hold == hold && limb.State != LimbState.Moving;
            return PointOn(limb.Id, hold, here ? limb.Aside : IsShared(limb, hold) ? 1f : 0f);
        }

        /// <param name="aside">From 0 in the middle of the hold to 1 at the side of this hand.</param>
        public Vector3 PointOn(Limb limb, int hold, float aside)
        {
            HoldData h = Holds[hold];
            if (aside == 0f) return h.Position;
            // The left hand is on the left, and on a hold turned sideways it is the lower one.
            Vector3 along = new Vector3(h.Direction.y, -h.Direction.x, 0f).normalized;
            if (along.x + 0.01f * along.y < 0f) along = -along;
            return h.Position + along * (limb.Side() * aside * HandRoom);
        }

        public static float HangReach(LimbData limb) => limb.Reach * HangLength;

        /// <summary>Where a limb without a hold hangs still.</summary>
        public Vector3 HangPoint(LimbData limb)
        {
            Vector3 point = Hips + Root(limb) - Up * HangReach(limb);
            if (!limb.Id.IsHand() && HangsOnHands) point.z -= LeanReach;
            point.z = Mathf.Max(point.z, Hover);
            return point;
        }

        /// <summary>What this limb, as tired as it is, would get from its hold with the shoulder or the hip joint in this place.</summary>
        public Contact ContactOf(LimbData limb, Vector3 root) => ContactOf(limb, limb.Hold, root);

        /// <summary>
        /// A leg gives as much as the weaker of its two links: the foothold, or the thigh that keeps it bent. Both get tired.
        /// An arm has no such limit: the grip gives in first, and with the limit all holds were equally hard.
        /// </summary>
        public Contact ContactOf(LimbData limb, int hold, Vector3 root)
        {
            Contact contact = GripOf(limb, hold, root);
            float strength = Fatigue.Strength(limb.Energy, Tuning);
            contact.Capacity *= strength;
            if (!limb.Id.IsHand() && Tuning.fatigue) contact.Muscle = MuscleLimit(limb, contact.Position, root) * strength;
            return contact;
        }

        /// <summary>What the hold alone gives to a rested limb.</summary>
        public Contact GripOf(LimbData limb, int hold, Vector3 root)
        {
            HoldData h = Holds[hold];
            Vector3 point = GripPoint(limb, hold), axis = point - root;
            Vector3 direction = h.DirectionFor(limb.Id);
            float q = GripQuality.Evaluate(direction, h.Friction, limb.Id.IsHand() ? axis : -axis);
            return new Contact { Position = point, Direction = direction, Friction = h.Friction, Capacity = h.Capacity(limb.Id) * q };
        }

        /// <summary>What the thigh of a rested leg gives with the foot here. The ankle keeps its place next to the tip.</summary>
        public float MuscleLimit(LimbData leg, Vector3 tip, Vector3 root) =>
            Fatigue.MuscleLimit(Vector3.Distance(root, tip + Pose.End[(int)leg.Id] - Pose.Tip[(int)leg.Id]), Tuning);

        /// <summary>Moves the hips until every planted limb reaches its hold.</summary>
        public Vector3 ClampToReach(Vector3 hips) => ClampToReach(hips, PlantedMask);

        /// <param name="holding">One bit for every limb that keeps the body.</param>
        public Vector3 ClampToReach(Vector3 hips, int holding)
        {
            // The shoulder that turns towards the wall must not enter it.
            float nearest = Mathf.Max(BodyModel.MinWallDistance, 0.07f + Mathf.Abs(Root(Limbs[0]).z));
            for (int pass = 0; pass < 12; pass++)
            {
                bool moved = false;
                hips.z = Mathf.Clamp(hips.z, nearest, BodyModel.MaxWallDistance);
                foreach (LimbData limb in Limbs)
                {
                    if ((holding & 1 << (int)limb.Id) == 0) continue;
                    Vector3 offset = hips + Root(limb) - limb.Tip;
                    float distance = offset.magnitude, reach = limb.Reach - ReachMargin;
                    if (distance <= reach) continue;
                    hips -= offset * ((distance - reach) / distance);
                    moved = true;
                }
                if (!moved) break;
            }
            return hips;
        }

        public static Vector3 ClampToSphere(Vector3 point, Vector3 center, float radius) =>
            center + Vector3.ClampMagnitude(point - center, radius);
    }
}
