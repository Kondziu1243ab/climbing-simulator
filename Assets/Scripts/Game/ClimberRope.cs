using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>
    /// The rope from the top of the wall to the harness. In a fall it pulls the ragdoll, and the simulation says where it stops.
    /// On the wall it is only a picture: the auto belay takes in the slack and does not help the climber.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class ClimberRope : MonoBehaviour
    {
        /// <summary>The belay hangs this far over the last hold and off the wall (m).</summary>
        const float OverTheWall = 0.8f, OffTheWall = 0.45f;
        /// <summary>On an overhang the rope runs through a point closer to the climber, at most this far out (m). From the top of the wall the body would swing away by metres.</summary>
        const float Out = 1f;
        /// <summary>How far the slack rope bends off the wall in its middle (m), and how fast it gets straight.</summary>
        const float Slack = 0.12f, TautSeconds = 0.15f;
        const float BodyRadius = 0.12f;
        const int Points = 24;

        [SerializeField] Climber climber;
        [SerializeField] Material material;

        LineRenderer line;
        float slack = 1f;

        /// <summary>The height of the belay, along the wall.</summary>
        public static float HighestPoint(Board board)
        {
            float highest = board.Finish?.Position.y ?? 0f;
            foreach (Hold hold in board.Holds) highest = Mathf.Max(highest, board.ToWall(hold.transform.position).y);
            return highest + OverTheWall;
        }

        /// <summary>Where the rope comes from, above the climber.</summary>
        public static Vector3 Top(Vector3 hips, Vector3 up, float highest) =>
            new Vector3(hips.x, Mathf.Min(highest, hips.y + Out / Mathf.Max(Mathf.Abs(up.z), 0.001f)), OffTheWall);

        void Start()
        {
            line = new GameObject("Line").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.widthMultiplier = 0.014f;
            line.positionCount = Points;
        }

        void LateUpdate()
        {
            slack = Mathf.MoveTowards(slack, climber.Falls ? 0f : 1f, Time.deltaTime / TautSeconds);
            Board board = climber.Board;
            SkeletonPose pose = climber.SmoothPose;
            Vector3 top = board.ToWorld(climber.RopeTop), harness = board.ToWorld(pose.WaistPoint + pose.Facing * BodyRadius);
            Vector3 bend = board.DirectionToWorld(Vector3.forward) * (Slack * slack);
            for (int i = 0; i < Points; i++)
            {
                // More points next to the body, where the camera looks.
                float along = i / (Points - 1f), part = along * along;
                line.SetPosition(i, Vector3.Lerp(harness, top, part) + bend * Mathf.Sin(Mathf.PI * part));
            }
        }
    }
}
