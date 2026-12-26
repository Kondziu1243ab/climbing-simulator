using ClimbingSim.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClimbingSim.Game
{
    /// <summary>
    /// The falling body: 16 parts moved by the physics of Unity. On the wall it only waits. It takes over the pose that the player sees
    /// with its speed, and gives a pose back, so the view and the camera do not know about it.
    /// The parts and joints are made once. A joint measures its limits from the place where it was made: here the middle of its range.
    /// </summary>
    public sealed class ClimberRagdoll
    {
        /// <summary>Layer of the parts. They touch the wall and the ground, but not each other: parts that overlap at the start would fly apart.</summary>
        public const int Layer = 6;
        const int Pelvis = 0, Belly = 1, Chest = 2, Head = 3, Limbs = 4;
        /// <summary>Solver work per step. More than usual, because the limbs are light and the torso is heavy.</summary>
        const int Iterations = 16, SpeedIterations = 4;
        /// <summary>A part that starts a bit inside the wall is pushed out slowly (m/s).</summary>
        const float PushOut = 0.3f;
        /// <summary>The fastest a part may turn at the start (rad/s). A joint of the pose can twitch in its last step.</summary>
        const float MostSpin = 40f;
        /// <summary>In this time (s) the stretched joints close and the muscles get tense. At once it looks like a kick.</summary>
        const float SettleSeconds = 0.3f;
        /// <summary>How much stronger than the muscle the end of the range of a joint is.</summary>
        const float LimitSpring = 40f;
        /// <summary>Tiny hands would shake. Smallest moment of inertia in kg m2.</summary>
        const float LeastInertia = 0.004f;

        /// <summary>Part of the pull of the rope that the hands take, so it gets to the chest.</summary>
        const float ChestPart = 0.75f;

        sealed class Part
        {
            public Rigidbody Body, Above;
            public ConfigurableJoint Joint;
            /// <summary>Where the joint is on the part above, and where it was when the body let go.</summary>
            public Vector3 Place, StartPlace;
            public float Length, Spring, Damper;
            public Vector3 Base => Body.position;
            public Vector3 End => Body.position + Body.rotation * new Vector3(0f, Length, 0f);
        }

        readonly GameObject root;
        readonly Part[] parts = new Part[Limbs + 12];
        /// <summary>Turn of a part against its parent in the middle of the range of its joint.</summary>
        readonly Quaternion[] rest = new Quaternion[Limbs + 12];
        readonly PhysicsMaterial skin;
        float settled, mass;

        /// <summary>Whether the body falls now.</summary>
        public bool Active { get; private set; }

        public ClimberRagdoll(Scene scene)
        {
            root = new GameObject("Ragdoll");
            SceneManager.MoveGameObjectToScene(root, scene);
            skin = new PhysicsMaterial("Skin") { dynamicFriction = 0.35f, staticFriction = 0.35f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };

            // Masses and their centres for 70 kg: de Leva 1996. The torso has three parts, or 30 kg would hang on an arm of 2 kg.
            const float waist = SkeletonPose.Waist * BodyModel.Torso, ribs = SkeletonPose.Ribs * BodyModel.Torso;
            Quaternion up = Quaternion.identity;
            Create(Pelvis, "Pelvis", -1, Vector3.zero, up, waist, 7.8f, 0.4f, 0.11f);
            Create(Belly, "Belly", Pelvis, new Vector3(0f, waist, 0f), up, ribs - waist, 11.4f, 0.5f, 0.105f);
            Create(Chest, "Chest", Belly, new Vector3(0f, ribs - waist, 0f), up, BodyModel.Torso - ribs, 11.2f, 0.5f, 0.12f);
            Create(Head, "Head", Chest, new Vector3(0f, BodyModel.Torso - ribs, 0f), up, BodyModel.Head, 4.9f, 0.6f, 0.09f);
            Ball(Belly, 25f, 20f, 150f, 15f);
            Ball(Chest, 25f, 20f, 150f, 15f);
            Ball(Head, 45f, 60f, 12f, 1.5f);

            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                bool hand = limb.IsHand();
                int upper = Limbs + 3 * i, lower = upper + 1, end = upper + 2;
                Vector3 joint = BodyModel.Root(limb) - (hand ? new Vector3(0f, ribs, 0f) : Vector3.zero);
                // Where the muscles pull the limb in the air: arms in front of the chest, thighs and knees half bent.
                // It is also the middle of the range: a cone around it covers what BodyModel.OverHipRange allows.
                Vector3 along = hand ? new Vector3(0.5f * limb.Side(), 0.1f, 0.86f) : new Vector3(0.15f * limb.Side(), -0.55f, 0.8f);
                Quaternion turn = Hinged(along, hand ? Vector3.left : Vector3.right);
                float bend = (180f - (hand ? BodyModel.MinElbowAngle : BodyModel.MinKneeAngle)) / 2f;
                string name = limb.ToString();
                Create(upper, name + "Upper", hand ? Chest : Pelvis, joint, turn, hand ? BodyModel.UpperArm : BodyModel.Thigh, hand ? 1.9f : 9.9f, hand ? 0.58f : 0.41f, hand ? 0.04f : 0.06f);
                Create(lower, name + "Lower", upper, Vector3.up * parts[upper].Length, Quaternion.Euler(bend, 0f, 0f), hand ? BodyModel.Forearm : BodyModel.Shank,
                    hand ? 1.1f : 3f, hand ? 0.46f : 0.44f, hand ? 0.033f : 0.045f);
                Create(end, name + "End", lower, Vector3.up * parts[lower].Length, hand ? up : Quaternion.Euler(-80f, 0f, 0f), hand ? BodyModel.Hand : BodyModel.Foot,
                    hand ? 0.4f : 1f, 0.5f, 0.033f);
                Ball(upper, hand ? 110f : 75f, hand ? 100f : 60f, hand ? 6f : 20f, hand ? 1.2f : 5f);
                Hinge(lower, bend + 3f, hand ? 3f : 12f, hand ? 0.5f : 2f);
                Ball(end, hand ? 75f : 55f, 30f, hand ? 0.6f : 1.5f, hand ? 0.05f : 0.15f);
            }
        }

        /// <summary>The body lets go: from now on physics moves it.</summary>
        /// <param name="before">Pose one step earlier. The difference is the speed.</param>
        public void Begin(Board board, SkeletonPose before, SkeletonPose now, float dt)
        {
            Active = true;
            PlaceParts(board, now);
            // On the wall a stretched arm or leg gives a little. The joints start as they are, or they would snap shut in the first step.
            foreach (Part part in parts)
                if (part.Joint != null) part.StartPlace = part.Above.transform.InverseTransformPoint(part.Body.transform.position);
            Settle(0f);
            Vector3 World(Vector3 wall) => board.ToWorld(wall);
            for (int i = 0; i < parts.Length; i++)
            {
                Rigidbody body = parts[i].Body;
                (Vector3 from, Vector3 to) = Ends(now, i);
                (Vector3 oldFrom, Vector3 oldTo) = Ends(before, i);
                Vector3 start = (World(from) - World(oldFrom)) / dt, end = (World(to) - World(oldTo)) / dt, line = World(to) - World(from);
                body.isKinematic = false;
                body.detectCollisions = true;
                body.linearVelocity = Vector3.Lerp(start, end, body.centerOfMass.y / parts[i].Length);
                body.angularVelocity = Vector3.ClampMagnitude(Vector3.Cross(line, end - start) / line.sqrMagnitude, MostSpin);
            }
        }

        /// <summary>Of the hips, in the world.</summary>
        public Vector3 Velocity => parts[Pelvis].Body.linearVelocity;

        /// <summary>Back on the wall: the parts wait for the next fall.</summary>
        public void Stop()
        {
            Active = false;
            foreach (Part part in parts) Park(part.Body);
        }

        public void Destroy()
        {
            Remove(root);
            Remove(skin);
        }

        /// <summary>Call once before every step of physics.</summary>
        /// <param name="pose">Gets the place of the body, in wall space.</param>
        public void Step(Board board, SkeletonPose pose, float dt)
        {
            if (settled < 1f) Settle(Mathf.Min(1f, settled + dt / SettleSeconds));
            Read(board, pose);
        }

        /// <summary>
        /// Length of the rope, without a load, that stops the hips so much lower. Off an overhang the body then swings out under the top of the wall
        /// and gets lower still, but not down to the ground.
        /// </summary>
        public static float RopeLength(Vector3 top, Vector3 hips, float drop, float lowest) =>
            Mathf.Min(Vector3.Distance(top, hips + Vector3.down * drop), top.y - lowest) - Rope.Give;

        /// <summary>The rope pulls at the harness. Call after Step.</summary>
        /// <param name="top">Where the rope hangs, in the world.</param>
        /// <param name="length">Its length without a load.</param>
        /// <returns>The pull in body weights.</returns>
        public float HangOn(Vector3 top, float length)
        {
            Rigidbody pelvis = parts[Pelvis].Body;
            Vector3 way = top - pelvis.position;
            float distance = way.magnitude;
            way /= distance;
            float tension = Rope.Tension(distance - length, -Vector3.Dot(pelvis.linearVelocity, way));
            Vector3 force = way * (tension * mass * -Physics.gravity.y);
            // A person holds on to the rope and stays upright. Pulled at the hips alone, this body would hang with its head down.
            pelvis.AddForce(force * (1f - ChestPart));
            parts[Chest].Body.AddForceAtPosition(force * ChestPart, parts[Chest].End);
            return tension;
        }

        void Settle(float amount)
        {
            settled = amount;
            foreach (Part part in parts)
            {
                ConfigurableJoint joint = part.Joint;
                if (joint == null) continue;
                joint.connectedAnchor = Vector3.Lerp(part.StartPlace, part.Place, settled);
                joint.angularXDrive = joint.angularYZDrive = new JointDrive { positionSpring = part.Spring * settled, positionDamper = part.Damper, maximumForce = float.MaxValue };
                if (joint.angularYMotion != ConfigurableJointMotion.Limited) continue;
                joint.angularXLimitSpring = joint.angularYZLimitSpring = new SoftJointLimitSpring { spring = LimitSpring * part.Spring * settled + 1f, damper = part.Damper };
            }
        }

        void Read(Board board, SkeletonPose pose)
        {
            pose.Hips = board.ToWall(parts[Pelvis].Base);
            pose.Neck = board.ToWall(parts[Chest].End);
            pose.HeadTop = board.ToWall(parts[Head].End);
            pose.Facing = board.DirectionToWall(parts[Chest].Body.rotation * Vector3.forward);
            pose.WaistOff = board.ToWall(parts[Belly].Base) - Vector3.Lerp(pose.Hips, pose.Neck, SkeletonPose.Waist);
            pose.RibsOff = board.ToWall(parts[Chest].Base) - Vector3.Lerp(pose.Hips, pose.Neck, SkeletonPose.Ribs);
            for (int i = 0; i < 4; i++)
            {
                int upper = Limbs + 3 * i;
                pose.Root[i] = board.ToWall(parts[upper].Base);
                pose.Middle[i] = board.ToWall(parts[upper + 1].Base);
                pose.End[i] = board.ToWall(parts[upper + 2].Base);
                pose.Tip[i] = board.ToWall(parts[upper + 2].End);
            }
            Vector3 sum = Vector3.zero;
            float mass = 0f;
            foreach (Part part in parts)
            {
                sum += part.Body.worldCenterOfMass * part.Body.mass;
                mass += part.Body.mass;
            }
            pose.CenterOfMass = board.ToWall(sum / mass);
        }

        /// <summary>Both ends of a part in a pose, in wall space.</summary>
        static (Vector3 From, Vector3 To) Ends(SkeletonPose pose, int part)
        {
            switch (part)
            {
                case Pelvis: return (pose.Hips, pose.WaistPoint);
                case Belly: return (pose.WaistPoint, pose.RibsPoint);
                case Chest: return (pose.RibsPoint, pose.Neck);
                case Head: return (pose.Neck, pose.HeadTop);
            }
            int limb = (part - Limbs) / 3;
            switch ((part - Limbs) % 3)
            {
                case 0: return (pose.Root[limb], pose.Middle[limb]);
                case 1: return (pose.Middle[limb], pose.End[limb]);
                default: return (pose.End[limb], pose.Tip[limb]);
            }
        }

        void PlaceParts(Board board, SkeletonPose pose)
        {
            // Hips and shoulders together show which way the body is turned.
            Vector3 right = board.DirectionToWorld(pose.Root[1] - pose.Root[0] + pose.Root[3] - pose.Root[2]);
            for (int i = 0; i < parts.Length; i++)
            {
                (Vector3 from, Vector3 to) = Ends(pose, i);
                Vector3 start = board.ToWorld(from), along = (board.ToWorld(to) - start).normalized;
                Quaternion turn;
                if (i < Head) turn = Hinged(along, right);
                else if (i > Head && (i - Limbs) % 3 < 2)
                {
                    // The bones on both sides of an elbow or a knee turn around the same axis.
                    int limb = (i - Limbs) / 3;
                    Vector3 upper = pose.Middle[limb] - pose.Root[limb], lower = pose.End[limb] - pose.Middle[limb];
                    turn = Hinged(along, Vector3.Cross(board.DirectionToWorld(upper), board.DirectionToWorld(lower)));
                }
                else
                {
                    // The shortest way from the middle of the range. The parent has its place already.
                    Quaternion middle = parts[i == Head ? Chest : i - 1].Body.transform.rotation * rest[i];
                    turn = Quaternion.FromToRotation(middle * Vector3.up, along) * middle;
                }
                parts[i].Body.transform.SetPositionAndRotation(start, turn);
            }
            Physics.SyncTransforms();
        }

        /// <summary>Turn of a bone along Y whose joint bends around X.</summary>
        static Quaternion Hinged(Vector3 along, Vector3 axis) => Quaternion.LookRotation(Vector3.Cross(axis, along), along);

        void Create(int index, string name, int parent, Vector3 place, Quaternion turn, float length, float mass, float centre, float radius)
        {
            var part = new GameObject(name) { layer = Layer };
            part.transform.SetParent(root.transform, false);
            Transform above = parent < 0 ? root.transform : parts[parent].Body.transform;
            part.transform.SetPositionAndRotation(above.TransformPoint(place), above.rotation * turn);
            var shape = part.AddComponent<CapsuleCollider>();
            bool foot = index >= Limbs + 6 && (index - Limbs) % 3 == 2;
            float back = foot ? 0.13f : 0f;     // the heel is behind the ankle
            shape.radius = radius;
            shape.height = length + back + 2f * radius * 0.6f;
            shape.center = new Vector3(0f, (length - back) / 2f, 0f);
            shape.sharedMaterial = skin;

            var body = part.AddComponent<Rigidbody>();
            body.mass = mass;
            this.mass += mass;
            body.excludeLayers = 1 << Layer;
            body.centerOfMass = new Vector3(0f, centre * length, 0f);
            float across = mass * (length * length / 12f + radius * radius / 4f), around = mass * radius * radius / 2f;
            body.inertiaTensor = Vector3.Max(new Vector3(across, around, across), Vector3.one * LeastInertia);
            body.inertiaTensorRotation = Quaternion.identity;
            body.linearDamping = 0f;
            body.angularDamping = 0.5f;
            body.solverIterations = Iterations;
            body.solverVelocityIterations = SpeedIterations;
            body.maxDepenetrationVelocity = PushOut;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Park(body);
            parts[index] = new Part { Body = body, Length = length, Place = place };
            rest[index] = turn;
            if (parent < 0) return;

            var joint = part.AddComponent<ConfigurableJoint>();
            parts[index].Joint = joint;
            parts[index].Above = parts[parent].Body;
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedBody = parts[parent].Body;
            joint.anchor = Vector3.zero;
            joint.connectedAnchor = place;
            joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Locked;
            joint.enablePreprocessing = false;
            joint.projectionMode = JointProjectionMode.PositionAndRotation;
            joint.projectionDistance = 0.02f;
            joint.projectionAngle = 8f;
        }

        /// <summary>Moves in a cone and turns around its own axis. A soft limit does not kick a limb that starts a bit outside of it.</summary>
        void Ball(int index, float cone, float twist, float spring, float damper)
        {
            ConfigurableJoint joint = Joint(index, Vector3.up, spring, damper);
            joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Limited;
            joint.lowAngularXLimit = new SoftJointLimit { limit = -twist };
            joint.highAngularXLimit = new SoftJointLimit { limit = twist };
            joint.angularYLimit = joint.angularZLimit = new SoftJointLimit { limit = cone };
        }

        /// <summary>An elbow or a knee: never over straight, never tighter than in BodyModel.</summary>
        void Hinge(int index, float half, float spring, float damper)
        {
            ConfigurableJoint joint = Joint(index, Vector3.right, spring, damper);
            joint.angularXMotion = ConfigurableJointMotion.Limited;
            joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Locked;
            joint.lowAngularXLimit = new SoftJointLimit { limit = -half };
            joint.highAngularXLimit = new SoftJointLimit { limit = half };
        }

        /// <summary>The muscles are weak and slow: enough to look alive, too weak to stop anything.</summary>
        ConfigurableJoint Joint(int index, Vector3 axis, float spring, float damper)
        {
            ConfigurableJoint joint = parts[index].Joint;
            joint.axis = axis;
            joint.secondaryAxis = axis == Vector3.up ? Vector3.right : Vector3.up;
            joint.rotationDriveMode = RotationDriveMode.XYAndZ;
            parts[index].Spring = spring;
            parts[index].Damper = damper;
            return joint;
        }

        static void Park(Rigidbody body)
        {
            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        static void Remove(Object target)
        {
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }
    }
}
