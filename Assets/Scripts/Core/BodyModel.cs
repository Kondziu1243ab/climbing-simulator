using UnityEngine;

namespace ClimbingSim.Core
{
    public enum Limb { LeftHand = 0, RightHand = 1, LeftFoot = 2, RightFoot = 3 }

    public static class LimbExtensions
    {
        public static bool IsHand(this Limb limb) => limb <= Limb.RightHand;
        /// <summary>-1 for left limbs, 1 for right limbs.</summary>
        public static float Side(this Limb limb) => ((int)limb & 1) == 0 ? -1f : 1f;
    }

    /// <summary>
    /// Skeleton 1.75 m tall, 70 kg (docs/analiza/04-plansze-testowe-i-szkielet.md, section 1).
    /// Segment masses and centres: de Leva 1996.
    /// </summary>
    public static class BodyModel
    {
        public const float Head = 0.32f, Torso = 0.50f;
        public const float UpperArm = 0.28f, Forearm = 0.27f, Hand = 0.10f;
        public const float Thigh = 0.42f, Shank = 0.43f;
        /// <summary>Ankle to toe, so that hip to toe is 0.94 m.</summary>
        public const float Foot = 0.09f;
        public const float ShoulderHalfWidth = 0.19f, HipHalfWidth = 0.09f;
        public const float ArmReach = UpperArm + Forearm + Hand, LegReach = Thigh + Shank + Foot;
        public const float ArmFold = 0.15f, LegFold = 0.30f;
        /// <summary>Smallest angle inside the elbow and the knee, in degrees.</summary>
        /// <summary>Part of the full length at which an arm or a leg counts as straight.</summary>
        public const float Straight = 0.995f;
        public const float MinElbowAngle = 35f, MinKneeAngle = 30f;
        /// <summary>Elbows and knees do not enter the wall.</summary>
        public const float JointClearance = 0.05f;
        /// <summary>Elbows and forearms stay this far from the middle line of the torso: half of the chest and half of the arm.</summary>
        public const float TorsoClearance = 0.16f;
        /// <summary>Hips stay this far from the wall.</summary>
        public const float MinWallDistance = 0.20f, MaxWallDistance = 0.55f;
        /// <summary>Centre of mass above the hips in the simplified Python model.</summary>
        public const float SimpleComHeight = 0.16f;

        public static float Reach(Limb limb) => limb.IsHand() ? ArmReach : LegReach;
        public static float Fold(Limb limb) => limb.IsHand() ? ArmFold : LegFold;

        /// <summary>Shoulder or hip joint relative to the hips, with an upright torso.</summary>
        public static Vector3 Root(Limb limb) => limb.IsHand()
            ? new Vector3(limb.Side() * ShoulderHalfWidth, Torso, 0f)
            : new Vector3(limb.Side() * HipHalfWidth, 0f, 0f);
    }

    /// <summary>Joint positions in wall space.</summary>
    public sealed class SkeletonPose
    {
        public Vector3 Hips, Neck, HeadTop, CenterOfMass;
        /// <summary>Where the belly points: at the wall, unless the body is turned.</summary>
        public Vector3 Facing = Vector3.back;
        /// <summary>Per limb: shoulder/hip, elbow/knee, wrist/ankle, palm/toe.</summary>
        public readonly Vector3[] Root = new Vector3[4], Middle = new Vector3[4], End = new Vector3[4], Tip = new Vector3[4];

        public void CopyFrom(SkeletonPose other)
        {
            Hips = other.Hips; Neck = other.Neck; HeadTop = other.HeadTop; CenterOfMass = other.CenterOfMass; Facing = other.Facing;
            for (int i = 0; i < 4; i++)
            {
                Root[i] = other.Root[i]; Middle[i] = other.Middle[i]; End[i] = other.End[i]; Tip[i] = other.Tip[i];
            }
        }

        public void SetLerp(SkeletonPose a, SkeletonPose b, float t)
        {
            Hips = Vector3.Lerp(a.Hips, b.Hips, t); Neck = Vector3.Lerp(a.Neck, b.Neck, t);
            HeadTop = Vector3.Lerp(a.HeadTop, b.HeadTop, t); CenterOfMass = Vector3.Lerp(a.CenterOfMass, b.CenterOfMass, t);
            Facing = Vector3.Slerp(a.Facing, b.Facing, t);
            for (int i = 0; i < 4; i++)
            {
                Root[i] = Vector3.Lerp(a.Root[i], b.Root[i], t); Middle[i] = Vector3.Lerp(a.Middle[i], b.Middle[i], t);
                End[i] = Vector3.Lerp(a.End[i], b.End[i], t); Tip[i] = Vector3.Lerp(a.Tip[i], b.Tip[i], t);
            }
        }

        /// <summary>
        /// For the picture only: a strongly bent limb can change the side of its elbow or wrist in one step,
        /// so here it swings over. Bones keep their length.
        /// </summary>
        /// <param name="shown">The pose from the previous frame.</param>
        public void LimitJointSwing(SkeletonPose shown, float maxDegrees)
        {
            float limit = maxDegrees * Mathf.Deg2Rad;
            for (int i = 0; i < 4; i++)
            {
                float upper = Vector3.Distance(Root[i], Middle[i]), lower = Vector3.Distance(Middle[i], End[i]);
                Vector3 bend = Vector3.ProjectOnPlane(Middle[i] - Root[i], End[i] - Root[i]);
                Vector3 end = Tip[i] + Vector3.RotateTowards(shown.End[i] - shown.Tip[i], End[i] - Tip[i], limit, 1f);
                float distance = Vector3.Distance(Root[i], end);
                // Halfway through its turn the wrist can be out of reach of the arm. Then it turns at once.
                if (distance < upper + lower && distance > Mathf.Abs(upper - lower) + 0.02f) End[i] = end;

                Vector3 axis = End[i] - Root[i], last = Vector3.ProjectOnPlane(shown.Middle[i] - shown.Root[i], axis);
                bend = Vector3.ProjectOnPlane(bend, axis);
                if (bend.sqrMagnitude < 1e-8f) bend = last;
                if (last.sqrMagnitude > 1e-6f) bend = Vector3.RotateTowards(last.normalized, bend.normalized, limit, 0f);
                distance = axis.magnitude;
                float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
                Middle[i] = Root[i] + axis / distance * along
                    + Vector3.ProjectOnPlane(bend, axis).normalized * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            }
        }

        /// <summary>For the picture only: moves the hips and the shoulders. Hands and feet stay where they are, but a limb that hangs goes with the body.</summary>
        public void ShiftBody(Vector3 hips, Vector3 shoulders, System.Func<Limb, bool> hangs)
        {
            Hips += hips;
            Neck += shoulders;
            HeadTop += shoulders;
            for (int i = 0; i < 4; i++)
            {
                Vector3 shift = i < 2 ? shoulders : hips;
                MoveEnds(i, shift, hangs((Limb)i) ? shift : Vector3.zero);
            }
        }

        /// <summary>For the picture only: moves a hand or a foot, and the elbow or the knee follows.</summary>
        public void ShiftTip(Limb limb, Vector3 shift) => MoveEnds((int)limb, Vector3.zero, shift);

        void MoveEnds(int i, Vector3 root, Vector3 tip)
        {
            float upper = Vector3.Distance(Root[i], Middle[i]), lower = Vector3.Distance(Middle[i], End[i]);
            Vector3 bend = Middle[i] - Root[i];
            Root[i] += root;
            End[i] += tip;
            Tip[i] += tip;
            Vector3 axis = End[i] - Root[i];
            float distance = axis.magnitude;
            // A straight limb gives a little instead of stopping the movement.
            if (distance >= upper + lower) Middle[i] = Root[i] + axis * (upper / (upper + lower));
            else
            {
                float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
                Middle[i] = Root[i] + axis / distance * along
                    + Vector3.ProjectOnPlane(bend, axis).normalized * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            }
        }

        /// <summary>Solves both arms and legs and the centre of mass from the hips, their turn, torso rotation and limb tips.</summary>
        public void Build(Vector3 hips, Quaternion body, Quaternion torso, Vector3[] tips)
        {
            Hips = hips;
            Facing = body * Vector3.back;
            Neck = hips + torso * new Vector3(0f, BodyModel.Torso, 0f);
            HeadTop = Neck + Quaternion.Slerp(body, torso, 0.5f) * new Vector3(0f, BodyModel.Head, 0f);
            for (int i = 0; i < 4; i++) SolveLimb((Limb)i, hips + torso * BodyModel.Root((Limb)i), tips[i], body);
            CenterOfMass = ComputeCenterOfMass();
        }

        void SolveLimb(Limb limb, Vector3 root, Vector3 tip, Quaternion body)
        {
            int i = (int)limb;
            bool hand = limb.IsHand();
            float upper = hand ? BodyModel.UpperArm : BodyModel.Thigh;
            float lower = hand ? BodyModel.Forearm : BodyModel.Shank;
            float tipLength = hand ? BodyModel.Hand : BodyModel.Foot;

            // The wrist hangs below the hold and the heel sits off the wall. Near full reach both line up with the limb.
            Vector3 toRoot = (root - tip).normalized;
            Vector3 rest = (hand ? new Vector3(0f, -0.8f, 0.6f) : new Vector3(0f, 0.35f, 0.95f)).normalized;
            Vector3 end = tip + rest * tipLength;
            float reach = (upper + lower) * BodyModel.Straight, whole = (root - tip).magnitude;
            if ((root - end).magnitude > reach)
            {
                // Exactly as far as needed. In steps, the elbow of an almost straight arm would jump by centimetres.
                float needed = Mathf.Acos(Mathf.Clamp((whole * whole + tipLength * tipLength - reach * reach) / (2f * whole * tipLength), -1f, 1f));
                end = tip + Vector3.RotateTowards(toRoot, rest, needed, 0f) * tipLength;
            }

            // A joint bends only so far. Then the wrist or the heel has to turn away from the body, along the wall.
            float angle = (hand ? BodyModel.MinElbowAngle : BodyModel.MinKneeAngle) * Mathf.Deg2Rad;
            float closest = Mathf.Sqrt(upper * upper + lower * lower - 2f * upper * lower * Mathf.Cos(angle));
            Vector3 away = new Vector3(-toRoot.x, -toRoot.y - 0.01f, 0f).normalized;
            away.z = 0.1f;
            if ((root - end).magnitude < closest)
            {
                Vector3 Turned(float part) => tip + Vector3.Slerp(rest, away.normalized, part) * tipLength;
                const float step = 0.05f;
                float high = step;
                while (high < 1f && (root - Turned(high)).magnitude < closest) high += step;
                float low = high - step;
                for (int s = 0; s < 8; s++)
                {
                    float middle = (low + high) / 2f;
                    if ((root - Turned(middle)).magnitude < closest) low = middle; else high = middle;
                }
                end = Turned(Mathf.Min(high, 1f));
            }

            Vector3 hint = body * (hand ? new Vector3(limb.Side() * 0.6f, -0.7f, 0.5f) : new Vector3(limb.Side() * 0.8f, 0.3f, 1f));
            Root[i] = root;
            End[i] = end;
            Tip[i] = tip;
            Middle[i] = TwoBone(root, end, upper, lower, hint);
            if (hand) Middle[i] = KeepOutOfTorso(root, Middle[i], end, limb.Side());
        }

        /// <summary>
        /// A hand on the other side of the body would pull the elbow through the chest. The elbow then swings
        /// outwards and up around the line of the arm, only as far as needed.
        /// </summary>
        Vector3 KeepOutOfTorso(Vector3 shoulder, Vector3 elbow, Vector3 wrist, float side)
        {
            float clearance = ArmClearance(elbow, wrist);
            if (clearance >= BodyModel.TorsoClearance) return elbow;
            const float step = 10f;
            Vector3 axis = (wrist - shoulder).normalized, center = shoulder + axis * Vector3.Dot(elbow - shoulder, axis), arm = elbow - center;
            Vector3 At(float angle) => center + Quaternion.AngleAxis(-side * angle, axis) * arm;
            float best = 0f;
            for (float angle = step; angle <= 180f; angle += step)
            {
                Vector3 turned = At(angle);
                if (turned.z < BodyModel.JointClearance) continue;
                float now = ArmClearance(turned, wrist);
                if (now > clearance) { clearance = now; best = angle; }
                if (now < BodyModel.TorsoClearance) continue;
                float low = angle - step, high = angle;
                for (int i = 0; i < 8; i++)
                {
                    float middle = (low + high) / 2f;
                    if (ArmClearance(At(middle), wrist) < BodyModel.TorsoClearance) low = middle; else high = middle;
                }
                return At(high);
            }
            return At(best);
        }

        /// <summary>Distance from the elbow and the upper half of the forearm to the middle line of the torso.</summary>
        float ArmClearance(Vector3 elbow, Vector3 wrist) =>
            Mathf.Min(DistanceToTorso(elbow), DistanceToTorso(Vector3.Lerp(elbow, wrist, 0.5f)));

        float DistanceToTorso(Vector3 point)
        {
            Vector3 spine = Neck - Hips;
            return Vector3.Distance(point, Hips + spine * Mathf.Clamp01(Vector3.Dot(point - Hips, spine) / spine.sqrMagnitude));
        }

        /// <summary>Position of the elbow or knee.</summary>
        public static Vector3 TwoBone(Vector3 root, Vector3 end, float upper, float lower, Vector3 hint)
        {
            Vector3 line = end - root;
            // Close to full length 1 mm of the limb moves the joint by 2 cm. A straight limb therefore keeps its last bend and its bones give a little.
            float distance = Mathf.Clamp(line.magnitude, Mathf.Abs(upper - lower) + 1e-3f, (upper + lower) * BodyModel.Straight);
            Vector3 dir = line.sqrMagnitude > 1e-10f ? line.normalized : Vector3.down;
            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 bend = hint - dir * Vector3.Dot(hint, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.forward - dir * dir.z;
            bend.Normalize();
            // Both bones share what a fully straight limb is longer.
            Vector3 center = root + dir * (along * Mathf.Max(1f, line.magnitude / distance));
            // Turn the joint around the line of the limb only as much as needed to stay in front of the wall.
            float need = height > 1e-4f ? (BodyModel.JointClearance - center.z) / height : -1f;
            if (bend.z < need)
            {
                Vector3 away = (Vector3.forward - dir * dir.z).normalized;
                float turn = Vector3.SignedAngle(bend, away, dir), low = 0f, high = 1f;
                for (int i = 0; i < 10; i++)
                {
                    float middle = (low + high) / 2f;
                    if ((Quaternion.AngleAxis(turn * middle, dir) * bend).z < need) low = middle; else high = middle;
                }
                bend = Quaternion.AngleAxis(turn * high, dir) * bend;
            }
            return center + bend * height;
        }

        Vector3 ComputeCenterOfMass()
        {
            Vector3 sum = 0.0694f * Vector3.Lerp(Neck, HeadTop, 0.5f) + 0.4346f * Vector3.Lerp(Neck, Hips, 0.43f);
            float mass = 0.0694f + 0.4346f;
            for (int i = 0; i < 4; i++)
            {
                bool hand = i < 2;
                float a = hand ? 0.0271f : 0.1416f, b = hand ? 0.0162f : 0.0433f, c = hand ? 0.0061f : 0.0137f;
                sum += a * Vector3.Lerp(Root[i], Middle[i], hand ? 0.58f : 0.41f)
                     + b * Vector3.Lerp(Middle[i], End[i], hand ? 0.46f : 0.44f)
                     + c * Vector3.Lerp(End[i], Tip[i], hand ? 0.79f : 0.44f);
                mass += a + b + c;
            }
            return sum / mass;
        }
    }
}
