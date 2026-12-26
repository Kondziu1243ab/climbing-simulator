using ClimbingSim.Core;
using TMPro;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>Clock, record, way to the button, countdown and result. Only reads the run. The final look comes in stages 5 and 6.</summary>
    [DefaultExecutionOrder(30)]
    public sealed class RunHud : MonoBehaviour
    {
        const float StartSignSeconds = 0.8f;
        const int GrabsWithHint = 4;    // the hint goes away once the player climbs
        const string Controls = "Przytrzymaj, celuj, puść:\nLT / RT   ręce (U / I)\nLB / RB   nogi (J / K)\nA   skok (spacja)\nLewa gałka   cel (WSAD)\nStart   od nowa (R)";

        [SerializeField] SpeedRun game;
        [SerializeField] TMP_Text clock, best, title, detail, hint, distance;
        [SerializeField] RectTransform progress;

        void LateUpdate()
        {
            Run run = game.Run;
            clock.text = Run.Format(run.Seconds);
            best.text = game.Best > 0f ? "Rekord " + Run.Format(game.Best) : "Jeszcze bez rekordu";

            ClimberSimulation climber = game.Climber.Simulation;
            SkeletonPose body = game.Climber.SmoothPose;        // in a fall only the picture knows where the body is
            float height = Mathf.Max(body.Tip[0].y, body.Tip[1].y), top = game.Finish.Position.y;
            progress.anchorMax = new Vector2(1f, Mathf.Clamp01(height / top));
            distance.text = $"do mety\n{Mathf.Max(0f, top - height):0} m";

            // The clock goes on. The reason stays while the climber hangs on the rope. After the finish it does not matter any more.
            FallReport? fall = run.State == RunState.Finished ? null : climber.Fall;
            title.text = fall.HasValue ? "Upadek" : Title(run);
            detail.text = fall.HasValue ? FallText.Describe(fall.Value) : Detail(run);
            hint.text = fall.HasValue || run.State == RunState.Finished || climber.GrabCount >= GrabsWithHint ? "" : Controls;
        }

        string Title(Run run) => run.State switch
        {
            RunState.Ready => game.Climber.Board.Title,
            RunState.Countdown => Mathf.CeilToInt(run.Countdown).ToString(),
            RunState.Running => run.Seconds < StartSignSeconds ? "START!" : "",
            _ => Run.Format(run.Seconds)
        };

        string Detail(Run run) => run.State switch
        {
            RunState.Ready => "A / Enter: zaczynaj",
            RunState.Finished => Result(run) + "\nA / Enter: jeszcze raz",
            _ => ""
        };

        string Result(Run run)
        {
            if (game.PreviousBest <= 0f) return "Pierwszy czas na tej ścianie!";
            float difference = run.Seconds - game.PreviousBest;
            return difference < 0f ? $"Nowy rekord!\nSzybciej o {-difference:0.00} s" : $"Do rekordu: {difference:0.00} s";
        }
    }
}
