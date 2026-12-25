using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>
    /// Follows the climber slightly from the side, so the body hides fewer holds. Right stick looks along the route.
    /// Before a jump it moves towards the aim, and then the flight does not leave the picture.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class ClimberCamera : MonoBehaviour
    {
        [SerializeField] Climber climber;
        [SerializeField] Vector3 offset = new Vector3(1.0f, 0.7f, 3.4f);
        [SerializeField] float lookHeight = 0.45f;
        [SerializeField] float smoothTime = 0.25f;
        [Tooltip("The same in a fall: a body that falls at 6 m/s would leave the picture.")]
        [SerializeField] float smoothTimeInAFall = 0.08f;
        [SerializeField, Range(0f, 1f)] float towardsJump = 0.35f;
        [SerializeField] Vector2 lookRange = new Vector2(0.8f, 1.8f);

        [Tooltip("How much the camera tilts with an overhang: 0 stays level, 1 looks straight at the wall.")]
        [SerializeField, Range(0f, 1f)] float overhangTilt = 0.4f;
        [SerializeField] float minHeight = 0.3f;

        Vector3 focus, velocity;
        Vector2 look, lookVelocity;
        int attempt = -1;

        void LateUpdate()
        {
            Vector3 target = climber.SmoothPose.Hips;
            ClimberSimulation sim = climber.Simulation;
            if (sim.JumpPhase != JumpPhase.None) target = Vector3.Lerp(target, sim.JumpAim, towardsJump);
            if (!climber.Falls) target.z = 0f;      // off an overhang the body falls away from the wall
            bool jump = attempt != climber.Attempt;
            attempt = climber.Attempt;
            focus = jump ? target : Vector3.SmoothDamp(focus, target, ref velocity, climber.Falls ? smoothTimeInAFall : smoothTime);
            look = Vector2.SmoothDamp(look, climber.Controls.Look * lookRange, ref lookVelocity, 0.15f);

            Board board = climber.Board;
            Vector3 center = focus + new Vector3(look.x, look.y, 0f);
            Quaternion tilt = Quaternion.Slerp(Quaternion.identity, board.transform.rotation, overhangTilt);
            Vector3 position = board.ToWorld(center) + tilt * new Vector3(offset.x, offset.y, -offset.z);
            position.y = Mathf.Max(position.y, minHeight);  // the ground is at zero
            transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(board.ToWorld(center + Vector3.up * lookHeight) - position, Vector3.up));
        }
    }
}
