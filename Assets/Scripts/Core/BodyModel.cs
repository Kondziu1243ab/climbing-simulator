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
        /// <summary>Part of the full length at which an arm or a leg counts as straight.</summary>
        public const float Straight = 0.995f;
        /// <summary>Smallest angle inside the elbow and the knee, in degrees.</summary>
        public const float MinElbowAngle = 35f, MinKneeAngle = 30f;
        /// <summary>The wrist hardly bends more than this, in degrees. People reach 70-80 with a free hand.</summary>
        public const float MaxWristBend = 65f;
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
        /// <summary>How strongly the chest and the head push an elbow away (per square metre).</summary>
        const float ChestWeight = 600f;
        // An elbow does not go where the wrist would bend this much over its limit.
        const float WristWeight = 10f, WristRoom = 5f;
        /// <summary>Elbows, knees and wrists turn at most this fast (degrees per second), and need this long to settle.</summary>
        const float JointSpeed = 360f, JointTime = 0.1f;
        /// <summary>A hold that slopes away from the wall by 20 degrees or more is held with the whole palm. A sine.</summary>
        public const float PalmSlope = 0.34f;
        /// <summary>A joint pushed by the wall may turn faster, a knee less so: it is a long lever. An elbow that nothing pushes sinks slowly, or it looks like a twitch.</summary>
        const float PushedByWall = 3.3f, KneePushedByWall = 1.5f, Unpushed = 0.4f;
        /// <summary>How fast the hand gets ready for a hold that pushes another way (per second, 2 is the way from a jug to an undercling).</summary>
        public const float GripSpeed = 6f;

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

        /// <summary>For the picture only: lowers one shoulder towards the hips. A planted hand stays, and its arm is never pulled longer than it is.</summary>
        public void SinkShoulder(Limb hand, float drop, bool hangs)
        {
            int i = (int)hand;
            Vector3 down = (Hips - Neck).normalized * drop;
            if (!hangs)
            {
                float now = Vector3.Distance(Root[i], End[i]), then = Vector3.Distance(Root[i] + down, End[i]);
                float longest = Mathf.Max(now, (BodyModel.UpperArm + BodyModel.Forearm) * BodyModel.Straight);
                if (then > longest) down *= (longest - now) / (then - now);
            }
            MoveEnds(i, down, hangs ? down : Vector3.zero);
            // The neck goes with the middle of the shoulders.
            Neck += down * 0.5f;
            HeadTop += down * 0.5f;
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
        /// <param name="grips">For every limb: which way its hold pushes, for a hand never towards the wall. Shorter than 1 on the way from one hold to another.</param>
        /// <param name="dt">Time since the last pose. Elbows, knees and wrists go on from there. Without it the pose is a new one.</param>
        public void Build(Vector3 hips, Quaternion body, Quaternion torso, Vector3[] tips, Vector3[] grips = null, float dt = float.PositiveInfinity)
        {
            Hips = hips;
            Facing = body * Vector3.back;
            Neck = hips + torso * new Vector3(0f, BodyModel.Torso, 0f);
            HeadTop = Neck + Quaternion.Slerp(body, torso, 0.5f) * new Vector3(0f, BodyModel.Head, 0f);
            for (int i = 0; i < 4; i++) SolveLimb((Limb)i, hips + torso * BodyModel.Root((Limb)i), tips[i], grips != null ? grips[i] : Vector3.up, body, dt);
            CenterOfMass = ComputeCenterOfMass();
        }

        void SolveLimb(Limb limb, Vector3 root, Vector3 tip, Vector3 grip, Quaternion body, float dt)
        {
            int i = (int)limb;
            bool hand = limb.IsHand();
            float upper = hand ? BodyModel.UpperArm : BodyModel.Thigh;
            float lower = hand ? BodyModel.Forearm : BodyModel.Shank;
            float tipLength = hand ? BodyModel.Hand : BodyModel.Foot;
            Vector3 lastBend = Middle[i] - Root[i], lastTip = End[i] - Tip[i];
            Vector3 toRoot = root - tip;
            float whole = toRoot.magnitude;
            toRoot /= whole;
            // Bones do not get longer: to catch a hold a bit too far the joint itself goes towards it.
            if (whole > BodyModel.Reach(limb)) root = tip + toRoot * (whole = BodyModel.Reach(limb));

            // The fingers hook the side that holds, so the wrist is on the other one: below a jug, on the inner side of a side pull.
            // It comes over the hold when the shoulder is on the side that holds. Under an undercling the hand lies almost flat, palm up.
            // The heel sits off the wall: on an edge a bit above the toes, on a flat wall below them, so that the front of the shoe lies on it.
            Vector3 push = new Vector3(grip.x, grip.y, 0f);
            float over = Mathf.InverseLerp(-0.4f, 0.6f, Vector3.Dot(toRoot, push)), flat = Mathf.Lerp(1f, 0.3f, -grip.y);
            Vector3 rest = hand
                ? push * (Mathf.Lerp(-0.8f, 0.3f, over) * flat) + Vector3.forward * Mathf.Lerp(0.6f, 0.95f, over)
                : new Vector3(0f, Mathf.Lerp(0.35f, -0.5f, Mathf.InverseLerp(0.5f, 1f, grip.z)), 0.95f);
            // On a sloper there is nothing to hook, so the whole palm lies along its surface.
            if (hand && grip.z > 0f) rest = Vector3.Lerp(rest, Vector3.forward * push.magnitude - push.normalized * grip.z, grip.z / PalmSlope);
            // A stretched limb pulls them into its line, a folded one pushes them away from the body.
            float fold = (hand ? BodyModel.MinElbowAngle : BodyModel.MinKneeAngle) * Mathf.Deg2Rad;
            float narrow = Opening(Mathf.Sqrt(upper * upper + lower * lower - 2f * upper * lower * Mathf.Cos(fold)));
            float wide = Opening((upper + lower) * BodyModel.Straight);
            float Opening(float length) =>
                Mathf.Acos(Mathf.Clamp((whole * whole + tipLength * tipLength - length * length) / (2f * whole * tipLength), -1f, 1f));
            Vector3 Fit(Vector3 way) => Quaternion.AngleAxis(
                Mathf.Clamp(Vector3.Angle(toRoot, way), narrow * Mathf.Rad2Deg, wide * Mathf.Rad2Deg), Vector3.Cross(toRoot, way)) * toRoot;
            // Next to the shoulder a folded arm has to push the wrist away from the body. Then it goes to the side and not into the wall.
            Vector3 OffTheWall(Vector3 way)
            {
                Vector3 off = Vector3.ProjectOnPlane(Vector3.forward, toRoot);
                float slope = off.magnitude, part = Vector3.Dot(way, toRoot);
                if (!hand || way.z >= 0f || slope < 1e-3f) return way;
                Vector3 across = way - toRoot * part, aside = Vector3.Cross(toRoot, off /= slope);
                float size = across.magnitude, lift = Mathf.Min(-part * toRoot.z / slope, size);
                return toRoot * part + off * lift + aside * (Mathf.Sign(Vector3.Dot(across, aside)) * Mathf.Sqrt(size * size - lift * lift));
            }
            Vector3 along = OffTheWall(Fit(rest));
            if (hand && lastBend.sqrMagnitude > 1e-6f)
            {
                // With the hand next to the shoulder the elbow is out to the side. The hand leans over to it before the wrist bends too far.
                Vector3 elbow = root + lastBend - tip;
                float tooMuch = Vector3.Angle(along, elbow - along * tipLength) - BodyModel.MaxWristBend;
                if (tooMuch > 0f) along = OffTheWall(Fit(Vector3.RotateTowards(along, elbow.normalized, tooMuch * Mathf.Deg2Rad, 0f)));
            }
            if (lastTip.sqrMagnitude > 1e-6f) along = Fit(Vector3.RotateTowards(lastTip.normalized, along, Swing(dt), 0f));

            Root[i] = root;
            Tip[i] = tip;
            End[i] = tip + along * tipLength;
            // Down and outwards. An elbow above a low hand points back as well, a knee points away from the wall.
            // A hold that pushes towards the middle of the body needs the elbow out and high.
            float gaston = Mathf.Max(0f, -grip.x * limb.Side());
            Vector3 hint = body * (hand
                ? new Vector3(limb.Side() * (0.6f + 0.6f * gaston), -0.8f + gaston, 0.5f * Mathf.Clamp01(toRoot.y) + 0.3f * gaston)
                : new Vector3(limb.Side() * 0.8f, 0.3f, 1f));
            Middle[i] = SolveJoint(root, End[i], upper, lower, hint.normalized, lastBend, dt, hand, -along);
        }

        static float Swing(float dt) => Mathf.Min(JointSpeed * Mathf.Deg2Rad * dt, 2f * Mathf.PI);

        /// <summary>
        /// Position of the elbow or the knee. It can turn around the line of the limb: it sinks towards the hint, it never enters
        /// the wall and an elbow keeps out of the chest and the head. It goes on from its last place to the nearest good one,
        /// so a better place on the other side does not make it jump.
        /// </summary>
        Vector3 SolveJoint(Vector3 root, Vector3 end, float upper, float lower, Vector3 hint, Vector3 last, float dt, bool elbow, Vector3 palm)
        {
            Vector3 line = end - root;
            // Close to full length 1 mm of the limb moves the joint by 2 cm. A straight limb therefore keeps its last bend and its bones give a little.
            float length = line.magnitude;
            float distance = Mathf.Clamp(length, Mathf.Abs(upper - lower) + 1e-3f, (upper + lower) * BodyModel.Straight);
            Vector3 axis = line / Mathf.Max(length, 1e-5f);
            float part = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - part * part));
            // Both bones share what a fully straight limb is longer.
            Vector3 center = root + axis * (part * Mathf.Max(1f, length / distance));

            // Angles are counted from the side turned away from the wall. Up to the limit the joint stays in front of the wall.
            Vector3 off = Vector3.ProjectOnPlane(Vector3.forward, axis);
            float slope = off.magnitude;
            off = slope > 1e-3f ? off / slope : Vector3.ProjectOnPlane(Vector3.up, axis).normalized;
            Vector3 side = Vector3.Cross(axis, off);
            float limit = Mathf.Acos(Mathf.Clamp((BodyModel.JointClearance - center.z) / Mathf.Max(height * slope, 1e-5f), -1f, 1f));
            bool open = limit > Mathf.PI - 1e-3f;
            float AngleOf(Vector3 way) => Mathf.Atan2(Vector3.Dot(way, side), Vector3.Dot(way, off));
            Vector3 At(float angle) => off * Mathf.Cos(angle) + side * Mathf.Sin(angle);
            float Bound(float angle) => open ? angle : Mathf.Clamp(angle, -limit, limit);
            float Cost(float angle)
            {
                Vector3 way = At(angle);
                float cost = -Vector3.Dot(way, hint);
                if (!elbow) return cost;
                float inside = Mathf.Max(0f, BodyModel.TorsoClearance - ArmClearance(center + way * height, end));
                float twisted = Mathf.Max(0f, Vector3.Angle(end - center - way * height, palm) - BodyModel.MaxWristBend - WristRoom) * Mathf.Deg2Rad;
                return cost + ChestWeight * inside * inside + WristWeight * twisted * twisted;
            }

            const float step = 5f * Mathf.Deg2Rad;
            float swing = Swing(dt), start, lowest, pushed = 0f;
            if (swing < Mathf.PI && Vector3.ProjectOnPlane(last, axis).sqrMagnitude > 1e-8f)
            {
                float now = AngleOf(last);
                lowest = Cost(start = Bound(now));
                // The wall comes closer than the elbow can get out of its way. For a moment it goes into its clearance.
                pushed = now - start;
                float push = (elbow ? PushedByWall : KneePushedByWall) * swing;
                pushed -= Mathf.Clamp(pushed, -push, push);
            }
            else
            {
                // A new pose starts in the best place of all.
                start = 0f;
                lowest = float.MaxValue;
                for (float angle = -limit; angle <= limit; angle += step)
                {
                    float cost = Cost(angle);
                    if (cost >= lowest) continue;
                    lowest = cost;
                    start = angle;
                }
            }

            // Downhill to the nearest lowest place.
            float wanted = start, stride = Cost(Bound(start + step)) < Cost(Bound(start - step)) ? step : -step;
            for (int k = 0; k < 36; k++)
            {
                float next = Bound(wanted + stride), cost = Cost(next);
                if (cost >= lowest) break;
                lowest = cost;
                wanted = next;
            }
            float before = Cost(wanted - step), after = Cost(wanted + step), bend = before - 2f * lowest + after;
            if (bend > 1e-6f) wanted = Bound(wanted + Mathf.Clamp(0.5f * step * (before - after) / bend, -step, step));

            // The wall already moves the knee. With its own turn on top of that it would flip over in a tenth of a second.
            if (!elbow && pushed != 0f) swing = 0f;
            if (elbow && swing < Mathf.PI && ArmClearance(center + At(start) * height, end) >= BodyModel.TorsoClearance) swing *= Unpushed;
            return center + At(start + pushed + Mathf.Clamp((wanted - start) * (1f - Mathf.Exp(-dt / JointTime)), -swing, swing)) * height;
        }

        /// <summary>Distance from the elbow and the upper half of the forearm to the middle line of the torso.</summary>
        float ArmClearance(Vector3 elbow, Vector3 wrist) =>
            Mathf.Min(DistanceToTorso(elbow), DistanceToTorso(Vector3.Lerp(elbow, wrist, 0.5f)));

        float DistanceToTorso(Vector3 point)
        {
            Vector3 spine = HeadTop - Hips;
            return Vector3.Distance(point, Hips + spine * Mathf.Clamp01(Vector3.Dot(point - Hips, spine) / spine.sqrMagnitude));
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
