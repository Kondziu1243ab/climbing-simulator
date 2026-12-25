using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>
    /// Capsule skeleton. Bone names and hierarchy follow Unity's Humanoid, so a realistic model can replace it later.
    /// Every bone points along its local Y axis.
    /// </summary>
    public sealed class ClimberView : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color LeftColor = new Color(0.15f, 0.40f, 0.85f), RightColor = new Color(0.95f, 0.50f, 0.10f);
        static readonly Color BodyColor = new Color(0.72f, 0.72f, 0.75f);
        /// <summary>A tired limb, and a body that is about to fall or a limb that has let go. Red is also the outline of the limb to blame: trouble now.</summary>
        static readonly Color TiredColor = new Color(1f, 0.88f, 0.1f), LosingColor = new Color(0.9f, 0.08f, 0.05f);
        /// <summary>How much thicker a tired forearm gets: climbers call it pumped.</summary>
        const float Pump = 0.6f;

        [SerializeField] Climber climber;
        [SerializeField] Material material;

        sealed class Bone { public Transform Transform; public Renderer Renderer; public float Width; }

        Bone hips, spine, chest, neck, head, pelvis, shoulders;
        readonly Bone[] upper = new Bone[4], lower = new Bone[4], end = new Bone[4];
        readonly SkeletonPose pose = new SkeletonPose();
        readonly FadeOut fadeOut = new FadeOut();
        MaterialPropertyBlock block;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            hips = Create("Hips", transform, 0.12f, 0.115f);
            spine = Create("Spine", hips.Transform, 0.18f, 0.105f);
            chest = Create("Chest", spine.Transform, 0.22f, 0.13f);
            neck = Create("Neck", chest.Transform, 0.10f, 0.05f);
            head = Create("Head", neck.Transform, 0.22f, 0.095f);
            // Not Humanoid bones: without them a turned body looks the same as a straight one.
            pelvis = Create("Pelvis", hips.Transform, 2f * BodyModel.HipHalfWidth, 0.075f);
            shoulders = Create("Shoulders", chest.Transform, 2f * BodyModel.ShoulderHalfWidth, 0.055f);
            string[] sides = { "Left", "Right" };
            for (int i = 0; i < 4; i++)
            {
                bool hand = i < 2;
                string side = sides[i & 1];
                upper[i] = Create(side + (hand ? "UpperArm" : "UpperLeg"), hand ? chest.Transform : hips.Transform,
                    hand ? BodyModel.UpperArm : BodyModel.Thigh, hand ? 0.045f : 0.07f);
                lower[i] = Create(side + (hand ? "LowerArm" : "LowerLeg"), upper[i].Transform,
                    hand ? BodyModel.Forearm : BodyModel.Shank, hand ? 0.036f : 0.05f);
                end[i] = Create(side + (hand ? "Hand" : "Foot"), lower[i].Transform, hand ? BodyModel.Hand : 0.22f, hand ? 0.035f : 0.038f);
            }
        }

        Bone Create(string name, Transform parent, float length, float radius)
        {
            var bone = new GameObject(name).transform;
            bone.SetParent(parent, false);
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(capsule.GetComponent<Collider>());
            capsule.name = name + "Shape";
            capsule.transform.SetParent(bone, false);
            capsule.transform.localPosition = new Vector3(0f, length / 2f, 0f);
            capsule.transform.localScale = new Vector3(radius * 2f, length / 2f + radius * 0.6f, radius * 2f);
            var renderer = capsule.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return new Bone { Transform = bone, Renderer = renderer, Width = radius * 2f };
        }

        void LateUpdate()
        {
            // The camera and the simulation keep the pose without these movements.
            pose.CopyFrom(climber.SmoothPose);
            if (climber.Falls) fadeOut.Apply(pose, Time.deltaTime);
            else
            {
                FeedbackMotion.Loosen(pose, climber.Feedback);
                if (climber.FeedbackSettings.Tired) FeedbackMotion.Tire(pose, climber.Feedback);
                if (climber.FeedbackSettings.Sway) FeedbackMotion.Sway(pose, climber.Feedback, Time.time);
                if (climber.FeedbackSettings.Slip) FeedbackMotion.Slip(pose, climber.Feedback);
                if (climber.FeedbackSettings.Tremble) FeedbackMotion.Tremble(pose, climber.Feedback, Time.time);
                if (climber.FeedbackSettings.Losing) FeedbackMotion.Shake(pose, climber.Feedback, Time.time);
                fadeOut.Remember(climber.SmoothPose, pose);
            }
            Color body = Color.Lerp(BodyColor, LosingColor, climber.FeedbackSettings.Losing ? climber.Feedback.Losing : 0f);
            Board board = climber.Board;
            Vector3 facing = board.DirectionToWorld(pose.Facing);
            Vector3 hipsPoint = board.ToWorld(pose.Hips), neckPoint = board.ToWorld(pose.Neck), top = board.ToWorld(pose.HeadTop);

            Vector3 waist = board.ToWorld(pose.WaistPoint), ribs = board.ToWorld(pose.RibsPoint);
            Place(hips, hipsPoint, waist, facing, body);
            Place(spine, waist, ribs, facing, body);
            Place(chest, ribs, neckPoint, facing, body);
            Place(neck, neckPoint, top, facing, body);
            Place(head, Vector3.Lerp(neckPoint, top, 0.35f), top, facing, body);
            Place(pelvis, board.ToWorld(pose.Root[2]), board.ToWorld(pose.Root[3]), facing, body);
            Place(shoulders, board.ToWorld(pose.Root[0]), board.ToWorld(pose.Root[1]), facing, body);
            for (int i = 0; i < 4; i++)
            {
                Color color = (i & 1) == 0 ? LeftColor : RightColor;
                if (climber.Simulation.ActiveLimb == (Limb)i) color = Color.Lerp(color, Color.white, 0.55f);
                float slipped = climber.FeedbackSettings.Losing ? climber.Feedback.Slipped((Limb)i) : 0f;
                Vector3 root = board.ToWorld(pose.Root[i]), middle = board.ToWorld(pose.Middle[i]);
                Vector3 wrist = board.ToWorld(pose.End[i]), tip = board.ToWorld(pose.Tip[i]);
                Place(upper[i], root, middle, facing, Color.Lerp(color, LosingColor, slipped));
                // The forearm and the calf get tired, not the whole limb: which side it is has to stay clear.
                float tired = climber.FeedbackSettings.Tired ? FeedbackMotion.Throb(climber.Feedback.Tired((Limb)i), Time.time) : 0f;
                color = Color.Lerp(Color.Lerp(color, TiredColor, tired), LosingColor, slipped);
                SetWidth(lower[i], 1f + Pump * tired);
                Place(lower[i], middle, wrist, facing, color);
                // The foot is drawn from the toes backwards through the ankle.
                if (i < 2) Place(end[i], wrist, tip, facing, color);
                else Place(end[i], tip, wrist, facing, color);
            }
        }

        static void SetWidth(Bone bone, float times)
        {
            Transform shape = bone.Renderer.transform;
            shape.localScale = new Vector3(bone.Width * times, shape.localScale.y, bone.Width * times);
        }

        void Place(Bone bone, Vector3 from, Vector3 to, Vector3 facing, Color color)
        {
            Vector3 along = to - from;
            Vector3 forward = Vector3.ProjectOnPlane(facing, along);
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.ProjectOnPlane(Vector3.down, along);
            bone.Transform.SetPositionAndRotation(from, Quaternion.LookRotation(forward, along));
            block.SetColor(BaseColor, color);
            bone.Renderer.SetPropertyBlock(block);
        }
    }
}
