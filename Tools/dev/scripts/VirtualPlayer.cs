using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ClimbingSim.Core;
using UnityEngine;

/// <summary>
/// Eight different people with a pad on the main wall, in the simulation alone. They have a dead zone, push the stick harder or softer,
/// think for a while and correct their aim only every few steps. AutoClimber is steadier than any of them.
/// </summary>
public static class VirtualPlayer
{
    struct Player
    {
        /// <summary>How strongly the stick answers to the distance, and for how many steps the hand keeps it.</summary>
        public float Gain;
        public int Hold;
        public float AirTime, Rest;
    }

    static readonly Player[] Players =
    {
        new Player { Gain = 5, Hold = 3, AirTime = 0.3f }, new Player { Gain = 5, Hold = 3, AirTime = 0.4f, Rest = 0.1f },
        new Player { Gain = 5, Hold = 3, AirTime = 0.3f, Rest = 0.3f }, new Player { Gain = 8, Hold = 2, AirTime = 0.3f },
        new Player { Gain = 20, Hold = 2, AirTime = 0.3f }, new Player { Gain = 20, Hold = 2, AirTime = 0.2f },
        new Player { Gain = 3, Hold = 3, AirTime = 0.3f }, new Player { Gain = 5, Hold = 3, AirTime = 0.6f, Rest = 0.3f }
    };

    public static string Run()
    {
        var reports = new string[Players.Length];
        Parallel.For(0, Players.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => reports[i] = Climb(SpeedWall.Layout, Players[i]));
        return "\n" + string.Join("\n", reports);
    }

    static string Climb(BoardLayout wall, Player player)
    {
        List<HoldData> holds = wall.Data();
        var sim = new ClimberSimulation(holds, wall.Start, wall.Up, new ClimberTuning());
        int steps = 0;
        var misses = new List<int>();
        var reaches = new List<float>();
        string stuck = "";

        void Step(Limb? limb, Vector2 stick)
        {
            for (int i = 0; i < player.Hold; i++, steps++) sim.Step(new ClimberInput { Selected = limb, Move = stick }, 0.01f);
        }

        for (int i = 0; i < wall.Moves.Count && stuck == ""; i++)
        {
            ClimbMove move = wall.Moves[i];
            if (move.Hold < 0) continue; // the button at the top
            Vector2 target = holds[move.Hold].Position;
            bool Holds() => sim.HoldOf(move.Limb) == move.Hold && sim.State(move.Limb) == LimbState.Planted;
            for (int attempt = 0; attempt < 4 && !Holds(); attempt++)
            {
                int begin = steps;
                Step(move.Limb, Vector2.zero);
                while ((steps - begin) * 0.01f < 3f && !(sim.Candidate == move.Hold && (steps - begin) * 0.01f > player.AirTime))
                    Step(move.Limb, DeadZone(Vector2.ClampMagnitude((target - (Vector2)sim.Aim) * player.Gain, 1f)));
                reaches.Add((steps - begin) * 0.01f);
                for (begin = steps; (steps - begin) * 0.01f < 0.6f && !Holds();) Step(null, Vector2.zero);
                if (!Holds()) misses.Add(i + 1);
                for (begin = steps; (steps - begin) * 0.01f < player.Rest;) Step(null, Vector2.zero);
            }
            if (!Holds()) stuck = $"   UTKNĄŁ na {i + 1}. ruchu ({move.Limb}, {wall.Holds[move.Hold].Kind})";
        }
        reaches.Sort();
        return $"  gałka x{player.Gain,-2} co {player.Hold} kroki, w powietrzu {player.AirTime:F1} s, przerwa {player.Rest:F1} s: {steps * 0.01f,4:F0} s, " +
            $"pudła {misses.Count} [{string.Join(", ", misses.Take(8))}], sięgnięcie {reaches[reaches.Count / 2]:F2} s, najdłuższe {reaches.Last():F2} s{stuck}";
    }

    static Vector2 DeadZone(Vector2 stick)
    {
        float length = stick.magnitude;
        return length < 0.125f ? Vector2.zero : stick / length * Mathf.Min(1f, (length - 0.125f) / 0.8f);
    }
}
