using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClimbingSim.Core;
using UnityEngine;

/// <summary>
/// Fingerprint of every step on all boards and on the main wall. Before a refactoring: Golden Save. After it: Golden Compare.
/// Everything the simulation shows is mixed in, so any change of behaviour, down to the last bit, gives another number.
/// CompareRested climbs without fatigue: against a reference of rested climbs it shows that fatigue changes nothing else.
/// CompareWithoutFalls does the same for falls: whoever loses the balance climbs on. CompareWithoutRope: a fall ends on the ground, as before the rope.
/// </summary>
public static class Golden
{
    const string Reference = "Recordings/golden.txt";

    public static string Save()
    {
        Directory.CreateDirectory("Recordings");
        string[] lines = Climbs();
        File.WriteAllLines(Reference, lines);
        return $"wzorzec zapisany: {lines.Length} przejść";
    }

    public static string Compare()
    {
        if (!File.Exists(Reference)) return "brak wzorca, najpierw Golden Save na kodzie sprzed zmiany";
        string[] before = File.ReadAllLines(Reference), now = Climbs();
        string[] different = now.Except(before).ToArray();
        return different.Length == 0 && before.Length == now.Length ? $"identycznie: {now.Length} przejść"
            : $"RÓŻNE {different.Length} z {now.Length} (wzorzec miał {before.Length}):\n" + string.Join("\n", different);
    }

    static bool rested, falls = true, rope = true;

    public static string CompareRested()
    {
        rested = true;
        try { return Compare(); }
        finally { rested = false; }
    }

    public static string CompareWithoutFalls()
    {
        falls = false;
        try { return Compare(); }
        finally { falls = true; }
    }

    public static string CompareWithoutRope()
    {
        rope = false;
        try { return Compare(); }
        finally { rope = true; }
    }

    static string[] Climbs()
    {
        var climbs = new List<Func<string>>();
        BoardLayout wall = SpeedWall.Layout;
        // The longest ones first, so that they do not wait for a free core.
        foreach (float air in new[] { 1f, 0.6f, 0.3f }) climbs.Add(() => Automatic(wall, 0f, air, 9000));
        foreach (BoardLayout board in BoardLayouts.All)
        {
            climbs.Add(() => Automatic(board, 1f, 0f, 6000));
            climbs.Add(() => Automatic(board, 0f, 0.7f, 6000));
            climbs.Add(() => Random(board, 1, Tuning()));
            climbs.Add(() => Random(board, 2, OddTuning()));
        }
        climbs.Add(() => Random(wall, 1, Tuning()));
        climbs.Add(() => Random(wall, 2, OddTuning()));
        return climbs.AsParallel().AsOrdered().Select(climb => climb()).ToArray();
    }

    static ClimberTuning Tuning() => new ClimberTuning { fatigue = !rested, canFall = falls, rope = rope };

    /// <summary>Settings that the game does not use, so their code is compared too.</summary>
    static ClimberTuning OddTuning() => new ClimberTuning { fatigue = !rested, canFall = falls, rope = rope, hipStick = false, hipAssist = 0.5f, limbSpeed = 2.2f, torsoSwing = 2f, heightWeight = 0.4f };

    static string Automatic(BoardLayout board, float pace, float air, int limit)
    {
        var holds = board.Data();
        var sim = new ClimberSimulation(holds, board.Start, board.Up, Tuning());
        var climber = new VirtualPlayer(holds, board.Moves, new PlayerStyle { Pace = pace, AirTime = air });
        var print = new Fingerprint();
        int steps = 0;
        for (; !climber.Done && steps < limit; steps++)
        {
            climber.Step(sim, 0.01f);
            print.Add(sim);
        }
        for (int i = 0; i < 100; i++)
        {
            sim.Step(default, 0.01f);
            print.Add(sim);
        }
        return $"automat {board.Name} {pace} {air} kroków {steps} {print}";
    }

    static string Random(BoardLayout board, int seed, ClimberTuning tuning)
    {
        var sim = new ClimberSimulation(board.Data(), board.Start, board.Up, tuning);
        var random = new System.Random(seed);
        var print = new Fingerprint();
        var input = new ClimberInput();
        for (int step = 0, left = 0; step < 1500; step++)
        {
            if (left-- <= 0)
            {
                left = random.Next(5, 70);
                input.Selected = random.Next(4) == 0 ? (Limb?)null : (Limb)random.Next(4);
                float angle = (float)(random.NextDouble() * 2 * Math.PI);
                input.Move = random.Next(5) == 0 ? Vector2.zero : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            sim.Step(input, 0.01f);
            print.Add(sim);
        }
        return $"losowo {board.Name} {seed} chwytów {sim.GrabCount} {print}";
    }

    sealed class Fingerprint
    {
        ulong value = 14695981039346656037UL;

        public void Add(ClimberSimulation sim)
        {
            Add(sim.Hips, sim.HipsTarget, sim.Velocity, sim.Aim);
            Add(sim.Turn, sim.CandidateQuality, sim.Residual, sim.Wobble);
            Add(sim.Candidate, sim.OutOfReach, sim.GrabCount, (int)sim.LastGrabbed, sim.ActiveLimb.HasValue ? (int)sim.ActiveLimb.Value : -1);
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                Add((int)sim.State(limb), sim.HoldOf(limb));
                Add(sim.Quality(limb), sim.Use(limb));
                Add(sim.Force(limb), sim.Pose.Root[i], sim.Pose.Middle[i], sim.Pose.End[i], sim.Pose.Tip[i]);
            }
            Add(sim.Pose.Neck, sim.Pose.HeadTop, sim.Pose.CenterOfMass, sim.Pose.Facing);
        }

        void Add(params Vector3[] points)
        {
            foreach (Vector3 point in points) Add(point.x, point.y, point.z);
        }

        void Add(params float[] numbers)
        {
            foreach (float number in numbers) Add(BitConverter.SingleToInt32Bits(number));
        }

        void Add(params int[] numbers)
        {
            foreach (int number in numbers) value = unchecked((value ^ (uint)number) * 1099511628211UL);
        }

        public override string ToString() => value.ToString("x16");
    }
}
