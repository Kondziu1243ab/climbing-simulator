using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// The picture of the way back to the wall: the body swings in on the rope, one hand catches its hold, then the other one, and the feet step on theirs.
    /// The simulation already stands on the holds in that time, so this decides nothing.
    /// </summary>
    public sealed class Regrab
    {
        /// <summary>When the limbs start to reach, one after another, and how long each of them needs. Parts of the whole way.</summary>
        static readonly float[] Starts = { 0f, 0.17f, 0.42f, 0.56f };
        const float Reaching = 0.42f;
        /// <summary>When the body is in its place.</summary>
        const float BodyArrives = 0.9f;
        /// <summary>A hand that holds pulls the body at most this far off its way (m). A hold further away has to wait until the body is closer.</summary>
        const float Pull = 0.12f;
        /// <summary>Faster swinging than this is not taken over from the rope (m/s).</summary>
        const float FastestSwing = 2.5f;
        /// <summary>Elbows, knees, wrists and ankles stay this far in front of the wall (m).</summary>
        const float OffTheWall = 0.04f;
        /// <summary>A bend smaller than this has no direction (m).</summary>
        const float StraightEnough = 0.03f;
        /// <summary>Elbows and knees turn around the limb at most this fast (radians per second).</summary>
        const float TurnSpeed = 10f;
        /// <summary>How fast an elbow or a knee leaves the straight line (m/s). A straight arm that is pushed together by a millimetre bends by centimetres.</summary>
        const float BendSpeed = 1.5f, HoldingBendSpeed = 8f;

        readonly SkeletonPose hanging = new SkeletonPose();
        readonly float[] starts = new float[4], bent = new float[4];
        readonly Vector3[] ends = new Vector3[4], loose = new Vector3[4], bends = new Vector3[4], axes = new Vector3[4];
        Vector3 swing;
        float way, last;

        /// <param name="velocity">Of the hips on the rope.</param>
        /// <param name="seconds">How long the whole way takes.</param>
        public void Begin(SkeletonPose hangs, Vector3 velocity, SkeletonPose wall, float seconds)
        {
            hanging.CopyFrom(hangs);
            swing = Vector3.ClampMagnitude(velocity, FastestSwing) * seconds;
            way = seconds;
            last = 0f;
            for (int i = 0; i < 4; i++)
            {
                bends[i] = BendOf(hangs, i);
                axes[i] = (hangs.End[i] - hangs.Root[i]).normalized;
                bent[i] = Vector3.ProjectOnPlane(hangs.Middle[i] - hangs.Root[i], axes[i]).magnitude;
            }
            // The hand and the foot that have a shorter way go first.
            for (int i = 0; i < 4; i += 2)
            {
                bool left = Vector3.Distance(hangs.End[i], wall.End[i]) <= Vector3.Distance(hangs.End[i + 1], wall.End[i + 1]);
                starts[left ? i : i + 1] = Starts[i];
                starts[left ? i + 1 : i] = Starts[i + 1];
            }
        }

        /// <summary>How far a limb is on its way to the hold. From 1 on it holds, if the body is close enough.</summary>
        float Part(Limb limb, float t) => Mathf.SmoothStep(0f, 1f, (t - starts[(int)limb]) / Reaching);

        /// <param name="t">From 0, on the rope, to 1, on the wall. Never goes back.</param>
        public void Show(SkeletonPose pose, SkeletonPose wall, float t)
        {
            pose.BlendBody(hanging, wall, Mathf.SmoothStep(0f, 1f, t / BodyArrives));
            pose.MoveAll(swing * (t * (1f - t) * (1f - t)));
            float inWall = BodyModel.MinWallDistance - pose.Hips.z;
            if (inWall > 0f) pose.MoveAll(Vector3.forward * inWall);

            Quaternion turned = Upright(pose) * Quaternion.Inverse(Upright(hanging));
            for (int i = 0; i < 4; i++) loose[i] = turned * (hanging.End[i] - hanging.Root[i]);
            for (int i = 0; i < 4; i++)
            {
                Vector3 missing = Missing(pose, wall, i, t);
                pose.MoveAll(Vector3.ClampMagnitude(missing, Pull));
            }
            // An arm never gets longer: the hand stretches out for a hold that is still too far.
            for (int i = 0; i < 4; i++) ends[i] -= Missing(pose, wall, i, t);
            float dt = (t - last) * way;
            last = t;
            for (int i = 0; i < 4; i++) Bend(pose, wall, i, t, turned, dt);
        }

        /// <summary>Finds the end of a limb, and how much it is out of reach.</summary>
        Vector3 Missing(SkeletonPose pose, SkeletonPose wall, int i, float t)
        {
            ends[i] = WayOfTheEnd(pose, wall, i, t);
            Vector3 whole = ends[i] - pose.Root[i];
            float longest = Mathf.Max((Upper(wall, i) + Lower(wall, i)) * BodyModel.Straight, Mathf.Lerp(loose[i].magnitude, Vector3.Distance(wall.Root[i], wall.End[i]), t));
            return whole.normalized * Mathf.Max(0f, whole.magnitude - longest);
        }

        static Quaternion Upright(SkeletonPose pose) => Quaternion.LookRotation(pose.Facing, pose.Neck - pose.Hips);
        static float Upper(SkeletonPose pose, int i) => Vector3.Distance(pose.Root[i], pose.Middle[i]);
        static float Lower(SkeletonPose pose, int i) => Vector3.Distance(pose.Middle[i], pose.End[i]);

        /// <summary>A hand goes up in front of the body and a bit to the side, a foot steps over the edge of its hold.</summary>
        Vector3 WayOfTheEnd(SkeletonPose pose, SkeletonPose wall, int i, float t)
        {
            float part = Part((Limb)i, t);
            Vector3 from = pose.Root[i] + loose[i], to = wall.End[i];
            Vector3 over = i < 2
                ? pose.Root[i] + new Vector3(0.35f * ((Limb)i).Side(), 0f, -0.35f)
                : (from + to) / 2f + new Vector3(0f, 0.05f, 0.2f);
            over.z = Mathf.Max(over.z, 2f * OffTheWall);
            Vector3 end = Vector3.Lerp(Vector3.Lerp(from, over, part), Vector3.Lerp(over, to, part), part);
            // Close to the shoulder the arm would fold and the elbow fly around it.
            if (i < 2) end = pose.Root[i] + (end - pose.Root[i]).normalized * Mathf.Lerp(loose[i].magnitude, Vector3.Distance(to, pose.Root[i]), part);
            // Softly: a hand or a foot that touches the wall slows down.
            float least = Mathf.Min(OffTheWall, Mathf.Lerp(from.z, to.z, part) - 1e-3f), room = 0.05f, close = end.z - least;
            if (close < room) end.z = least + room * Mathf.Exp(close / room - 1f);
            return Vector3.Lerp(end, to, Mathf.InverseLerp(0.9f, 1f, part));
        }

        void Bend(SkeletonPose pose, SkeletonPose wall, int i, float t, Quaternion turned, float dt)
        {
            float part = Part((Limb)i, t);
            float upper = Mathf.Lerp(Upper(hanging, i), Upper(wall, i), t), lower = Mathf.Lerp(Lower(hanging, i), Lower(wall, i), t);
            Vector3 root = pose.Root[i], axis = ends[i] - root;
            float distance = Mathf.Max(axis.magnitude, 0.01f);
            axis /= distance;
            float along = Mathf.Min((upper * upper - lower * lower + distance * distance) / (2f * distance), upper);
            float radius = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along)), rest = Mathf.Max((1f - t) * this.way + dt, 1e-4f);
            if (along > 0f && distance > along)
            {
                // The hand gives way by a few millimetres instead of the elbow.
                radius = Mathf.MoveTowards(bent[i], radius, Mathf.Max(Mathf.Lerp(BendSpeed, HoldingBendSpeed, part) * dt, Mathf.Abs(radius - bent[i]) * dt / rest));
                radius = Mathf.Min(radius, Mathf.Min(upper, lower));
                along = Mathf.Sqrt(upper * upper - radius * radius);
                ends[i] = root + axis * (along + Mathf.Sqrt(lower * lower - radius * radius));
            }
            bent[i] = radius;
            Vector3 middle = root + axis * along;
            Vector3 wanted = Vector3.Slerp(turned * BendOf(hanging, i), BendOf(wall, i), part);
            // The joint goes with the limb, and turns around it not faster than a joint can, but in time for the end. A direction found anew
            // in every step would flip over when the hand passes the shoulder.
            Vector3 way = Vector3.ProjectOnPlane(Quaternion.FromToRotation(axes[i], axis) * bends[i], axis).normalized;
            wanted = Vector3.ProjectOnPlane(wanted, axis);
            float angle = Vector3.SignedAngle(way, wanted, axis) * Mathf.Deg2Rad, clear = Mathf.Clamp01(wanted.magnitude * 2f);
            float most = Mathf.Max(TurnSpeed * clear * dt, Mathf.Abs(angle) * dt / rest);
            way = Quaternion.AngleAxis(Mathf.Clamp(angle, -most, most) * Mathf.Rad2Deg, axis) * way;
            axes[i] = axis;

            // The joint turns around the limb, out of the wall.
            Vector3 away = Vector3.ProjectOnPlane(Vector3.forward, axis);
            float free = Mathf.Min(OffTheWall, wall.Middle[i].z), slope = away.magnitude;
            if (radius * slope > 1e-4f && middle.z + radius * way.z < free)
            {
                away /= slope;
                float least = Mathf.Clamp((free - middle.z) / (radius * slope), -1f, 1f);
                Vector3 aside = Vector3.ProjectOnPlane(way, away) + Vector3.Cross(axis, away) * 0.001f;
                way = away * least + aside.normalized * Mathf.Sqrt(1f - least * least);
            }
            bends[i] = way;
            pose.Middle[i] = middle + way * radius;
            pose.End[i] = ends[i];
            pose.Tip[i] = ends[i] + Vector3.Slerp(turned * (hanging.Tip[i] - hanging.End[i]), wall.Tip[i] - wall.End[i], part);
            // Fingers that swing past the wall lie on it.
            pose.Tip[i].z = Mathf.Max(pose.Tip[i].z, Mathf.Min(0f, wall.Tip[i].z));
        }

        /// <summary>Which way an elbow or a knee points.</summary>
        static Vector3 BendOf(SkeletonPose pose, int i)
        {
            Vector3 bend = Vector3.ProjectOnPlane(pose.Middle[i] - pose.Root[i], pose.End[i] - pose.Root[i]);
            Vector3 usual = Upright(pose) * (i < 2 ? new Vector3(-0.3f * ((Limb)i).Side(), -0.4f, -1f) : new Vector3(-0.4f * ((Limb)i).Side(), 0f, 1f));
            return Vector3.Lerp(usual.normalized, bend.normalized, bend.magnitude / StraightEnough).normalized;
        }
    }
}
