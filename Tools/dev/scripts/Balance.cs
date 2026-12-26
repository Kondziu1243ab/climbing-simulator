using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using ClimbingSim.Core;
using UnityEngine;

/// <summary>
/// The whole game in numbers, in the simulation alone (plan 3.8): what a fall, a jump and haste cost with the rope, and how healthy the joints are.
/// Every method stops on its own after 50 seconds. Climbs that did not fit are left out and counted.
/// </summary>
public static class Balance
{
    const float Dt = 0.01f;
    const int Falls = 9;
    static Stopwatch clock;

    public static string FallsTrial() => PriceOfFalls(TrialWall.Layout);
    public static string FallsSprint() => PriceOfFalls(SprintWall.Layout);
    public static string FallsMain() => PriceOfFalls(SpeedWall.Layout);
    public static string JumpsTrial() => Jumps(TrialWall.Layout);
    public static string JumpsSprint() => Jumps(SprintWall.Layout);
    public static string JumpsMain() => Jumps(SpeedWall.Layout);
    public static string HasteTrial() => Haste(TrialWall.Layout);
    public static string HasteSprint() => Haste(SprintWall.Layout);

    /// <summary>Everybody climbs on after a fall, like a person.</summary>
    static string PriceOfFalls(BoardLayout wall)
    {
        PlayerStyle[] people = PlayerStyle.People.Concat(PlayerStyle.PeopleWithMistakes).ToArray();
        return All(people.Select((person, i) => (i < 8 ? $"bez błędów {i}" : $"z błędami {i - 8}", wall, person)));
    }

    static string Jumps(BoardLayout wall) => All(
        from habit in new[] { JumpHabit.Never, JumpHabit.Wisely, JumpHabit.Always }
        from i in Enumerable.Range(0, 8)
        select ($"{habit,-6} {i}", wall, PlayerStyle.People[i].With(style => style.Jumps = habit)));

    static string Haste(BoardLayout wall) => All(
        from order in new[] { MoveOrder.AsPlanned, MoveOrder.HandsFirst }
        from air in new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.6f, 0.8f, 1f, 1.5f }
        select ($"{order,-10} {air:F1} s", wall, new PlayerStyle { Pace = 0f, AirTime = air, Order = order, Attempts = 4, Limit = 3f }));

    static string All(IEnumerable<(string, BoardLayout, PlayerStyle)> climbs)
    {
        clock = Stopwatch.StartNew();
        (string name, BoardLayout wall, PlayerStyle player)[] all = climbs.ToArray();
        var lines = new string[all.Length];
        Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => lines[i] = all[i].name + ": " + Line(all[i].wall, all[i].player.With(style => style.Falls = Falls)));
        return $"\n{all[0].wall.Name}, {clock.Elapsed.TotalSeconds:F0} s liczenia\n" + string.Join("\n", lines);
    }

    static string Line(BoardLayout wall, PlayerStyle player)
    {
        if (clock.Elapsed.TotalSeconds > 45) return "pominięte";
        var falls = new List<string>();
        var before = new Queue<SkeletonPose>();
        int count = 0, steps = 0, out1 = 0;
        float knee = 0f, elbow = 0f, highest = 0f;
        VirtualPlayerReport report;
        try
        {
            report = VirtualPlayer.Climb(wall, player, watch: sim =>
            {
                if (clock.Elapsed.TotalSeconds > 50) throw new TimeoutException();
                steps++;
                if (sim.Residual > sim.Tuning.residualTolerance) out1++;
                if (sim.FallCount > count)
                {
                    count = sim.FallCount;
                    falls.Add($"{highest:F1} m {sim.Fall}");
                    before.Clear();
                }
                highest = sim.Hips.y;
                if (sim.Phase == ClimberPhase.Falling || sim.Phase == ClimberPhase.Returning) return;
                // How far a joint goes in one picture of a film, more than the ends of its limb.
                var pose = new SkeletonPose();
                pose.CopyFrom(sim.Pose);
                before.Enqueue(pose);
                if (before.Count <= 3) return;
                SkeletonPose last = before.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    float ends = Mathf.Max(Vector3.Distance(pose.Root[i], last.Root[i]), Vector3.Distance(pose.End[i], last.End[i]));
                    float more = Vector3.Distance(pose.Middle[i], last.Middle[i]) - ends;
                    if (i < 2) elbow = Mathf.Max(elbow, more);
                    else knee = Mathf.Max(knee, more);
                }
            });
        }
        catch (TimeoutException)
        {
            return "przerwane po 50 s";
        }
        string end = report.RunSeconds > 0f ? $"{report.RunSeconds,6:F1} s" : $"NIE ({report.Seconds:F0} s, ruch {report.Done}/{report.Moves}, utknął {report.FirstMiss})";
        return $"{end}, upadki {report.Falls}, skoki {report.Jumps}, energia {report.MinEnergy:F2}, bez równowagi {out1 * Dt:F1} s, kolano {knee * 100f:F0} cm, łokieć {elbow * 100f:F0} cm" +
            (falls.Count > 0 ? "\n        " + string.Join("\n        ", falls.GroupBy(fall => fall).Select(group => $"{group.Count()}x {group.Key}")) : "");
    }
}
