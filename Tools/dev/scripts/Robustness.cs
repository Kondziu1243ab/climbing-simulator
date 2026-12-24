using System;
using System.Linq;
using ClimbingSim.Core;
using UnityEngine;

/// <summary>
/// The hardest boards with slightly different settings. A result that holds only for one exact number is luck, not tuning.
/// Limit of the grace: 0.8 s.
/// </summary>
public static class Robustness
{
    static readonly (string Name, float Air)[] Boards = { ("P4", 1f), ("P5", 0f), ("P7", 1f) };

    static readonly (string Name, Action<ClimberTuning> Change, float Tempo)[] Changes =
    {
        ("bez zmian", tuning => { }, 1f), ("tempo -5%", tuning => { }, 0.95f), ("tempo +5%", tuning => { }, 1.05f),
        ("nogi +10%", tuning => tuning.legEffort *= 1.1f, 1f), ("nogi -10%", tuning => tuning.legEffort *= 0.9f, 1f),
        ("ręka +1 cm", tuning => tuning.armRoom += 0.01f, 1f), ("ręka -1 cm", tuning => tuning.armRoom -= 0.01f, 1f),
        ("ściana +15%", tuning => tuning.wallRoomWeight *= 1.15f, 1f), ("ściana -15%", tuning => tuning.wallRoomWeight *= 0.85f, 1f),
        ("wysokość +10%", tuning => tuning.heightWeight *= 1.1f, 1f), ("wysokość -10%", tuning => tuning.heightWeight *= 0.9f, 1f),
        ("gotowość +15%", tuning => tuning.readyWeight *= 1.15f, 1f), ("gotowość -15%", tuning => tuning.readyWeight *= 0.85f, 1f)
    };

    public static string Run()
    {
        var grace = (from board in Boards from change in Changes select (board, change)).AsParallel().AsOrdered().WithDegreeOfParallelism(4)
            .Select(pair => (pair.board, pair.change.Name, Grace: Grace(pair.board.Name, pair.board.Air * pair.change.Tempo, pair.change.Change))).ToArray();
        return "\n" + string.Join("\n", grace.GroupBy(row => row.board).Select(rows =>
            $"  {rows.Key.Name}, w powietrzu {rows.Key.Air} s: spada {rows.Count(row => row.Grace > 0.8f)}/{rows.Count()}, najwięcej łaski {rows.Max(row => row.Grace):F2} s | " +
            string.Join(", ", rows.Select(row => $"{row.Name} {row.Grace:F2}"))));
    }

    static float Grace(string name, float air, Action<ClimberTuning> change)
    {
        var tuning = new ClimberTuning();
        change(tuning);
        return VirtualPlayer.Climb(BoardLayouts.Get(name), new PlayerStyle { AirTime = air }, tuning).GraceUsed;
    }
}
