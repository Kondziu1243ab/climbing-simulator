using System.Diagnostics;
using System.Linq;
using ClimbingSim.Core;

/// <summary>Time of one step of the simulation on the whole main wall. Limit: 1 ms on average. Do not run next to anything else.</summary>
public static class StepCost
{
    public static string Run()
    {
        BoardLayout wall = SpeedWall.Layout;
        var holds = wall.Data();
        var sim = new ClimberSimulation(holds, wall.Start, wall.Up, new ClimberTuning());
        var climber = new VirtualPlayer(holds, wall.Moves, new PlayerStyle { Pace = 0f, AirTime = 0.6f });
        var times = new System.Collections.Generic.List<double>();
        var watch = new Stopwatch();
        while (!climber.Done && times.Count < 40000)
        {
            watch.Restart();
            climber.Step(sim, 0.01f);
            times.Add(watch.Elapsed.TotalMilliseconds);
        }
        double[] sorted = times.OrderBy(time => time).ToArray();
        return $"kroków {sorted.Length}, średnio {times.Average():F2} ms, mediana {sorted[sorted.Length / 2]:F2} ms, 99% poniżej {sorted[(int)(0.99 * sorted.Length)]:F2} ms";
    }
}
