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
        /// <summary>Time spent on the way to a chosen hold.</summary>
        public float PlaceTime;

        // Result of the last force solution.
        public Vector3 Force;
        public float Quality, Use;
        /// <summary>How close the force is to the edge of friction. At 1 the limb is about to slip.</summary>
        public float Slip;

        public LimbData(Limb id) => Id = id;

        public float Reach => BodyModel.Reach(Id);
    }

    /// <summary>
    /// State shared by the parts of the simulation, and the geometry of a body that hangs on its holds.
    /// LimbControl moves the limbs, HipPlanner chooses a place for the hips, BodyMotion moves the weight, Balance solves the forces.
    /// </summary>
    sealed class ClimberBody
    {
        public const float Hover = 0.05f, ReachMargin = 0.002f;
        const float HangLength = 0.93f;  // a free limb hangs almost straight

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

        public bool HandsPlanted => Limbs[0].State == LimbState.Planted && Limbs[1].State == LimbState.Planted;

        public bool HandsHeld => Limbs[0].State != LimbState.Free && Limbs[1].State != LimbState.Free;

        /// <summary>The hold that a limb has or is about to have, or -1.</summary>
        public int NextHold(LimbData limb) => limb.State == LimbState.Moving ? Aimed : limb.Hold;

        /// <summary>Shoulder or hip joint relative to the hips, turned with the body, with an upright torso.</summary>
        public Vector3 Root(LimbData limb) => Rotation * BodyModel.Root(limb.Id);

        /// <summary>Where a limb that is not free belongs: at its goal or on its hold.</summary>
        public Vector3 Target(LimbData limb) => limb.State == LimbState.Moving ? Goal : Holds[limb.Hold].Position;

        public static float HangReach(LimbData limb) => limb.Reach * HangLength;

        /// <summary>Where a limb without a hold hangs still.</summary>
        public Vector3 HangPoint(LimbData limb)
        {
            Vector3 point = Hips + Root(limb) - Up * HangReach(limb);
            point.z = Mathf.Max(point.z, Hover);
            return point;
        }

        /// <summary>What the hold of this limb would give with the shoulder or the hip joint in this place.</summary>
        public Contact ContactOf(LimbData limb, Vector3 root) => ContactOf(limb, limb.Hold, root);

        public Contact ContactOf(LimbData limb, int hold, Vector3 root)
        {
            HoldData h = Holds[hold];
            Vector3 axis = h.Position - root;
            float q = GripQuality.Evaluate(h.Direction, h.Friction, limb.Id.IsHand() ? axis : -axis);
            return new Contact { Position = h.Position, Direction = h.Direction, Friction = h.Friction, Capacity = h.Capacity * q };
        }

        /// <summary>Moves the hips until every planted limb reaches its hold.</summary>
        public Vector3 ClampToReach(Vector3 hips)
        {
            // The shoulder that turns towards the wall must not enter it.
            float nearest = Mathf.Max(BodyModel.MinWallDistance, 0.07f + Mathf.Abs(Root(Limbs[0]).z));
            for (int pass = 0; pass < 12; pass++)
            {
                bool moved = false;
                hips.z = Mathf.Clamp(hips.z, nearest, BodyModel.MaxWallDistance);
                foreach (LimbData limb in Limbs)
                {
                    if (limb.State != LimbState.Planted) continue;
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
