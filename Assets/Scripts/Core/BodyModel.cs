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
        // How far the thigh goes from hanging straight down, every 45 degrees around: to the wall, out, to the side, back and out, back.
        // Norms: 128 forwards, 33-45 to the side, 17 backwards. To the side it goes further here: a climber is open there and turns the pelvis too.
        static readonly float[] ThighOut = { 130f, 115f, 75f, 30f, 17f }, ThighIn = { 130f, 50f, 25f, 20f, 17f };

        /// <summary>By how many degrees the thigh is over the range of a hip.</summary>
        /// <param name="thigh">From the hip to the knee, turned as the pelvis is.</param>
        public static float OverHipRange(Vector3 thigh, float side)
        {
            float lifted = Vector3.Angle(Vector3.down, thigh), around = Mathf.Atan2(thigh.x * side, -thigh.z) * Mathf.Rad2Deg / 45f;
            float[] range = around >= 0f ? ThighOut : ThighIn;
            around = Mathf.Abs(around);
            int from = Mathf.Min(3, (int)around);
            return Mathf.Max(0f, lifted - Mathf.Lerp(range[from], range[from + 1], around - from));
        }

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
        /// <summary>How strongly a knee keeps the thigh in the range of the hip.</summary>
        const float HipWeight = 10f;
        /// <summary>Elbows, knees and wrists turn at most this fast (degrees per second), and need this long to settle.</summary>
        const float JointSpeed = 360f, JointTime = 0.1f;
        /// <summary>A knee is slower: a crouched body moves a little, and a quick knee swings the whole thigh around. Part of JointSpeed, and seconds.</summary>
        const float KneeSpeed = 0.33f, KneeTime = 0.4f;
        // Hips this high over the toes (m) leave the knees enough room anyway, this low they are in a full crouch and need this much of it from the wall.
        const float CrouchFrom = 0.5f, FullCrouch = 0.2f, KneeRoom = 0.4f;
        /// <summary>A thigh this far (degrees) over the range of the hip looks for a place all around, not only for the nearest one.</summary>
        const float WrongSide = 10f;
        /// <summary>A hold that slopes away from the wall by 20 degrees or more is held with the whole palm. A sine.</summary>
        public const float PalmSlope = 0.34f;
        /// <summary>A joint pushed by the wall may turn faster, a knee less so: it is a long lever. An elbow that nothing pushes sinks slowly, or it looks like a twitch.</summary>
        const float PushedByWall = 3.3f, KneePushedByWall = 1.5f, Unpushed = 0.4f;
        /// <summary>How fast the hand gets ready for a hold that pushes another way (per second, 2 is the way from a jug to an undercling).</summary>
        public const float GripSpeed = 6f;

        /// <summary>Where the back bends, as a part of the way from the hips to the neck.</summary>
        public const float Waist = 0.24f, Ribs = 0.58f;

        public Vector3 Hips, Neck, HeadTop, CenterOfMass;
        /// <summary>How far these two points are off the straight line from the hips to the neck. On the wall the back is straight, a falling body bends.</summary>
        public Vector3 WaistOff, RibsOff;
        public Vector3 WaistPoint => Vector3.Lerp(Hips, Neck, Waist) + WaistOff;
        public Vector3 RibsPoint => Vector3.Lerp(Hips, Neck, Ribs) + RibsOff;
        /// <summary>Where the belly points: at the wall, unless the body is turned.</summary>
        public Vector3 Facing = Vector3.back;
        /// <summary>Per limb: shoulder/hip, elbow/knee, wrist/ankle, palm/toe.</summary>
        public readonly Vector3[] Root = new Vector3[4], Middle = new Vector3[4], End = new Vector3[4], Tip = new Vector3[4];

        public void CopyFrom(SkeletonPose other)
        {
            Hips = other.Hips; Neck = other.Neck; HeadTop = other.HeadTop; CenterOfMass = other.CenterOfMass; Facing = other.Facing;
            WaistOff = other.WaistOff; RibsOff = other.RibsOff;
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
            WaistOff = Vector3.Lerp(a.WaistOff, b.WaistOff, t); RibsOff = Vector3.Lerp(a.RibsOff, b.RibsOff, t);
            for (int i = 0; i < 4; i++)
            {
                Root[i] = Vector3.Lerp(a.Root[i], b.Root[i], t); Middle[i] = Vector3.Lerp(a.Middle[i], b.Middle[i], t);
                End[i] = Vector3.Lerp(a.End[i], b.End[i], t); Tip[i] = Vector3.Lerp(a.Tip[i], b.Tip[i], t);
            }
        }

        /// <summary>
        /// For the picture only: the way from one pose to a very different one. Every bone turns, so it keeps its length. SetLerp would shorten it on the way.
        /// </summary>
        public void Blend(SkeletonPose a, SkeletonPose b, float t)
        {
            Hips = Vector3.Lerp(a.Hips, b.Hips, t);
            Vector3 waist = Hips + Turned(a.WaistPoint - a.Hips, b.WaistPoint - b.Hips, t), ribs = waist + Turned(a.RibsPoint - a.WaistPoint, b.RibsPoint - b.WaistPoint, t);
            Neck = ribs + Turned(a.Neck - a.RibsPoint, b.Neck - b.RibsPoint, t);
            HeadTop = Neck + Turned(a.HeadTop - a.Neck, b.HeadTop - b.Neck, t);
            WaistOff = waist - Vector3.Lerp(Hips, Neck, Waist);
            RibsOff = ribs - Vector3.Lerp(Hips, Neck, Ribs);
            Facing = Vector3.Slerp(a.Facing, b.Facing, t).normalized;
            CenterOfMass = Vector3.Lerp(a.CenterOfMass, b.CenterOfMass, t);
            for (int i = 0; i < 4; i++)
            {
                Vector3 from = i < 2 ? a.Neck : a.Hips, to = i < 2 ? b.Neck : b.Hips;
                Root[i] = (i < 2 ? Neck : Hips) + Turned(a.Root[i] - from, b.Root[i] - to, t);
                Middle[i] = Root[i] + Turned(a.Middle[i] - a.Root[i], b.Middle[i] - b.Root[i], t);
                End[i] = Middle[i] + Turned(a.End[i] - a.Middle[i], b.End[i] - b.Middle[i], t);
                Tip[i] = End[i] + Turned(a.Tip[i] - a.End[i], b.Tip[i] - b.End[i], t);
            }
            // A bone that turns can go through the wall on the way. The whole body then keeps further away.
            float inWall = Mathf.Min(0f, a.Closest, b.Closest) - Closest;
            if (inWall <= 0f) return;
            Vector3 away = Vector3.forward * inWall;
            Hips += away; Neck += away; HeadTop += away; CenterOfMass += away;
            for (int i = 0; i < 4; i++) { Root[i] += away; Middle[i] += away; End[i] += away; Tip[i] += away; }
        }

        /// <summary>How far from the wall the closest joint is. Below zero it is in the wall.</summary>
        float Closest
        {
            get
            {
                float closest = Mathf.Min(Hips.z, Neck.z, HeadTop.z);
                for (int i = 0; i < 4; i++) closest = Mathf.Min(closest, Mathf.Min(Root[i].z, Middle[i].z), Mathf.Min(End[i].z, Tip[i].z));
                return closest;
            }
        }

        static Vector3 Turned(Vector3 from, Vector3 to, float t) => Vector3.Slerp(from, to, t);

        /// <summary>For the picture only: adds a part of the way from one pose to another.</summary>
        public void Shift(SkeletonPose from, SkeletonPose to, float part)
        {
            Hips += (to.Hips - from.Hips) * part; Neck += (to.Neck - from.Neck) * part; HeadTop += (to.HeadTop - from.HeadTop) * part;
            for (int i = 0; i < 4; i++)
            {
                Root[i] += (to.Root[i] - from.Root[i]) * part; Middle[i] += (to.Middle[i] - from.Middle[i]) * part;
                End[i] += (to.End[i] - from.End[i]) * part; Tip[i] += (to.Tip[i] - from.Tip[i]) * part;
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
            Vector3 leftKnee = Middle[2] - Root[2], rightKnee = Middle[3] - Root[3];
            for (int i = 0; i < 4; i++) SolveLimb((Limb)i, hips + torso * BodyModel.Root((Limb)i), tips[i], grips != null ? grips[i] : Vector3.up, body, dt);
            // The weight comes first. A thigh is a seventh of the body: with the knee of the picture every swing of it moved the centre of mass
            // by up to 4 cm, and the balance on hard holds with it.
            CenterOfMass = ComputeCenterOfMass();
            SitBack();
            SolveKnee(Limb.LeftFoot, leftKnee, body, dt);
            SolveKnee(Limb.RightFoot, rightKnee, body, dt);
        }

        /// <summary>
        /// In a crouch a person sits back: the pelvis goes away from the wall and the chest leans forwards, so the knees fit in front of the body.
        /// Only the picture does it. The shoulders, the feet and the weight stay: moving the whole body away changed the balance on every hard hold.
        /// </summary>
        void SitBack()
        {
            const float leg = (BodyModel.Thigh + BodyModel.Shank) * BodyModel.Straight;
            float back = 0f;
            for (int i = 2; i < 4; i++) back = Mathf.Max(back, Mathf.InverseLerp(CrouchFrom, FullCrouch, Root[i].y - Tip[i].y) * (KneeRoom - Hips.z));
            if (back <= 0f) return;

            Vector3 spine = Hips - Neck;
            Vector3 Sits(float far) => (spine + Vector3.forward * far).normalized * spine.magnitude - spine;
            // The other leg may be straight already, and a pelvis that sits back also rises.
            bool Fits(float far) => (Root[2] + Sits(far) - End[2]).magnitude <= leg && (Root[3] + Sits(far) - End[3]).magnitude <= leg;
            if (!Fits(back))
            {
                float tooFar = back;
                back = 0f;
                for (int step = 0; step < 8; step++)
                {
                    float half = (back + tooFar) / 2f;
                    if (Fits(half)) back = half;
                    else tooFar = half;
                }
            }
            Vector3 sits = Sits(back);
            Hips += sits;
            Root[2] += sits;
            Root[3] += sits;
        }

        void SolveKnee(Limb foot, Vector3 lastBend, Quaternion body, float dt)
        {
            int i = (int)foot;
            Middle[i] = SolveJoint(Root[i], End[i], BodyModel.Thigh, BodyModel.Shank, (body * KneeWay(foot.Side())).normalized, lastBend, dt, false, Vector3.zero, body, foot.Side());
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
            if (!hand)
            {
                // The picture of the knee comes later. For the weight it is always out and away from the wall.
                var knees = new JointCircle(root, End[i], upper, lower);
                Middle[i] = knees.At(knees.Bound(knees.AngleOf(body * KneeWay(limb.Side()))));
                return;
            }
            // Down and outwards. An elbow above a low hand points back as well.
            // A hold that pushes towards the middle of the body needs the elbow out and high.
            float gaston = Mathf.Max(0f, -grip.x * limb.Side());
            Vector3 hint = body * new Vector3(limb.Side() * (0.6f + 0.6f * gaston), -0.8f + gaston, 0.5f * Mathf.Clamp01(toRoot.y) + 0.3f * gaston);
            Middle[i] = SolveJoint(root, End[i], upper, lower, hint.normalized, lastBend, dt, true, -along, body, limb.Side());
        }

        /// <summary>All places of an elbow or a knee between two ends of a limb.</summary>
        readonly struct JointCircle
        {
            public readonly Vector3 Axis;
            /// <summary>Angles are counted from the side turned away from the wall. Up to the limit the joint stays in front of the wall.</summary>
            public readonly float Limit;
            readonly Vector3 center, off, side;
            readonly float height;

            public JointCircle(Vector3 root, Vector3 end, float upper, float lower)
            {
                Vector3 line = end - root;
                // Close to full length 1 mm of the limb moves the joint by 2 cm. A straight limb therefore keeps its last bend and its bones give a little.
                float length = line.magnitude;
                float distance = Mathf.Clamp(length, Mathf.Abs(upper - lower) + 1e-3f, (upper + lower) * BodyModel.Straight);
                Axis = line / Mathf.Max(length, 1e-5f);
                float part = (upper * upper - lower * lower + distance * distance) / (2f * distance);
                height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - part * part));
                // Both bones share what a fully straight limb is longer.
                center = root + Axis * (part * Mathf.Max(1f, length / distance));
                off = Vector3.ProjectOnPlane(Vector3.forward, Axis);
                float slope = off.magnitude;
                off = slope > 1e-3f ? off / slope : Vector3.ProjectOnPlane(Vector3.up, Axis).normalized;
                side = Vector3.Cross(Axis, off);
                Limit = Mathf.Acos(Mathf.Clamp((BodyModel.JointClearance - center.z) / Mathf.Max(height * slope, 1e-5f), -1f, 1f));
            }

            public Vector3 Way(float angle) => off * Mathf.Cos(angle) + side * Mathf.Sin(angle);
            public Vector3 At(float angle) => center + Way(angle) * height;
            public float Bound(float angle) => Limit > Mathf.PI - 1e-3f ? angle : Mathf.Clamp(angle, -Limit, Limit);
            public float AngleOf(Vector3 way) => Mathf.Atan2(Vector3.Dot(way, side), Vector3.Dot(way, off));
        }

        static Vector3 KneeWay(float side) => new Vector3(side * 0.8f, 0.3f, 1f);

        static float Swing(float dt) => Mathf.Min(JointSpeed * Mathf.Deg2Rad * dt, 2f * Mathf.PI);

        /// <summary>
        /// Position of the elbow or the knee. It can turn around the line of the limb: it sinks towards the hint, it never enters
        /// the wall, an elbow keeps out of the chest and the head, and a knee stays where a hip can take it. It goes on from its last place to the nearest good one,
        /// so a better place on the other side does not make it jump.
        /// </summary>
        Vector3 SolveJoint(Vector3 root, Vector3 end, float upper, float lower, Vector3 hint, Vector3 last, float dt, bool elbow, Vector3 palm, Quaternion body, float outside)
        {
            var circle = new JointCircle(root, end, upper, lower);
            Vector3 axis = circle.Axis;
            float limit = circle.Limit;
            float Bound(float angle) => circle.Bound(angle);
            Vector3 At(float angle) => circle.At(angle);
            Quaternion pelvis = Quaternion.Inverse(body);
            float Over(float angle) => BodyModel.OverHipRange(pelvis * (At(angle) - root), outside);
            float Cost(float angle)
            {
                Vector3 joint = At(angle);
                float cost = -Vector3.Dot(circle.Way(angle), hint);
                if (!elbow)
                {
                    float over = Over(angle) * Mathf.Deg2Rad;
                    return cost + HipWeight * over * over;
                }
                float inside = Mathf.Max(0f, BodyModel.TorsoClearance - ArmClearance(joint, end));
                float twisted = Mathf.Max(0f, Vector3.Angle(end - joint, palm) - BodyModel.MaxWristBend - WristRoom) * Mathf.Deg2Rad;
                return cost + ChestWeight * inside * inside + WristWeight * twisted * twisted;
            }

            const float step = 5f * Mathf.Deg2Rad;
            float swing = Swing(dt), start, lowest, pushed = 0f;
            if (swing < Mathf.PI && Vector3.ProjectOnPlane(last, axis).sqrMagnitude > 1e-8f)
            {
                float now = circle.AngleOf(last);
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
            // A knee on the wrong side of the hip does not get back by itself: the way there first gets worse.
            if (!elbow && Over(wanted) > WrongSide)
                for (float angle = -limit; angle <= limit; angle += step)
                {
                    float cost = Cost(angle);
                    if (cost >= lowest) continue;
                    lowest = cost;
                    wanted = angle;
                }
            float before = Cost(wanted - step), after = Cost(wanted + step), bend = before - 2f * lowest + after;
            if (bend > 1e-6f) wanted = Bound(wanted + Mathf.Clamp(0.5f * step * (before - after) / bend, -step, step));

            // The wall already moves the knee. With its own turn on top of that it would flip over in a tenth of a second.
            if (!elbow && pushed != 0f) swing = 0f;
            if (elbow && swing < Mathf.PI && ArmClearance(At(start), end) >= BodyModel.TorsoClearance) swing *= Unpushed;
            if (!elbow && swing < Mathf.PI) swing *= KneeSpeed;
            return At(start + pushed + Mathf.Clamp((wanted - start) * (1f - Mathf.Exp(-dt / (elbow ? JointTime : KneeTime))), -swing, swing));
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
