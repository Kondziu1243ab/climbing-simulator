using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ClimbingSim.Core;

/// <summary>
/// Eight people with a pad on the walls of the main mode, in the simulation alone. Run: without mistakes. Mistakes: they go wrong and use
/// other orders of moves. Who they are and how often they go wrong is decided in PlayerStyle.
/// </summary>
public static class Players
{
    public static string Run() => Climb(PlayerStyle.People);

    public static string Mistakes() => Climb(PlayerStyle.PeopleWithMistakes);

    static string Climb(IReadOnlyList<PlayerStyle> players)
    {
        var climbs = (from wall in Walls.All from player in players select (wall, player)).ToArray();
        var lines = new string[climbs.Length];
        Parallel.For(0, climbs.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => lines[i] = Line(climbs[i].wall, climbs[i].player));
        return "\n" + string.Join("\n", lines);
    }

    static string Line(BoardLayout wall, PlayerStyle player)
    {
        VirtualPlayerReport report = VirtualPlayer.Climb(wall, player);
        string end = report.RunSeconds > 0f ? "" : report.Fall.HasValue ? $"   SPADA w {report.FallMove + 1}. ruchu, {report.Fall}"
            : $"   UTKNĄŁ na {report.FirstMiss + 1}. ruchu ({wall.Moves[report.FirstMiss].Limb})";
        return $"  {wall.Name}: gałka x{player.Gain,-2} co {player.Reaction} kroki, w powietrzu {player.AirTime:F1} s, przerwa {player.Rest:F1} s, {player.Order,-10}: " +
            $"{(report.RunSeconds > 0f ? report.RunSeconds : report.Seconds),6:F1} s, błędy {report.Mistakes,2}, pudła {report.Missed.Count} [{string.Join(", ", report.Missed.Take(8).Select(move => move + 1))}], " +
            $"najdłuższe sięgnięcie {report.LongestReach:F2} s, energia {report.MinEnergy:F2}, łaska {report.GraceUsed:F2} s{(report.Slips > 0 ? $", wyślizgnięcia {report.Slips}" : "")}{end}";
    }
}
