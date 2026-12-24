using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ClimbingSim.Core;
using UnityEngine;

/// <summary>
/// How the climber uses the legs on the main wall: do they push the body up, or does it walk like a spider?
/// Standing leg: a planted leg with the larger load. Every number is a median unless it says otherwise.
/// </summary>
public static class Legs
{
    // How long the limb is in the air at least. Without a break one move takes about half a second.
    static readonly (string Name, float Air)[] Tempos = { ("bez przerw", 0f), ("0,6 s", 0.6f), ("1 s", 1f) };
    // Rows of the parts of SpeedWall, in the order of the wall.
    static readonly (string Name, int Rows)[] Parts =
        { ("rozgrzewka", 5), ("zygzak", 8), ("boczne", 6), ("tarcie", 8), ("dalekie", 5), ("małe kraw.", 9), ("skośne", 8), ("sprint", 99) };

    sealed class Sample { public int Part; public Limb Limb; public float Straighter, Loaded, Hips, Strain, Elbow; }

    public static string Run()
    {
        var lines = new string[Tempos.Length];
        Parallel.For(0, Tempos.Length, t => lines[t] = Measure(SpeedWall.Layout, Tempos[t].Name, Tempos[t].Air, t == 1));
        return string.Join("\n", lines);
    }

    /// <summary>What the distance between hands and feet does: the same wall with all footholds lower.</summary>
    public static string LowerFeet()
    {
        float[] down = { 0f, 0.05f, 0.1f, 0.15f };
        var lines = new string[down.Length];
        Parallel.For(0, down.Length, k => lines[k] = Measure(Lowered(down[k]), $"stopnie {down[k] * 100f:F0} cm niżej", 0.6f, false));
        return string.Join("\n", lines);
    }

    /// <summary>Which cost of the hip planner keeps the climber crouched? One value is changed at a time.</summary>
    public static string Costs()
    {
        (string Name, ClimberTuning Tuning)[] cases =
        {
            ("dziś", new ClimberTuning()),
            ("nogi -50%", new ClimberTuning { legEffort = 1f }),
            ("nogi +50%", new ClimberTuning { legEffort = 3f }),
            ("bez miejsca na łokieć", new ClimberTuning { armRoomWeight = 0f }),
            ("bez miejsca przy ścianie", new ClimberTuning { wallRoomWeight = 0f }),
            ("bez gotowości", new ClimberTuning { readyWeight = 0f }),
            ("wysokość x3", new ClimberTuning { heightWeight = 3.6f }),
        };
        var lines = new string[cases.Length];
        Parallel.For(0, cases.Length, k => lines[k] = Measure(SpeedWall.Layout, cases[k].Name, 0.6f, false, cases[k].Tuning));
        return string.Join("\n", lines);
    }

    static BoardLayout Lowered(float down)
    {
        BoardLayout wall = SpeedWall.Layout;
        var holds = wall.Holds.Select(h => HoldCatalog.Get(h.Kind).ForHands ? h
            : new HoldPlacement(h.Kind, h.Position.x, h.Position.y - down, h.Rotation)).ToList();
        return new BoardLayout(wall.Name, wall.Title, 0f, holds, wall.Moves, width: 3f, finish: wall.Finish);
    }

    static string Measure(BoardLayout wall, string name, float air, bool parts, ClimberTuning tuning = null)
    {
        List<HoldData> holds = wall.Data();
        var grabs = new List<Sample>();
        var before = new LimbState[4];
        var knees = new List<float>();
        int steps = 0, deep = 0, bentStep = 0, footMoves = 0;
        VirtualPlayerReport report = VirtualPlayer.Climb(wall, new PlayerStyle { Pace = 0f, AirTime = air }, tuning, watch: sim =>
        {
            steps++;
            float left = Knee(sim, Limb.LeftFoot), right = Knee(sim, Limb.RightFoot);
            bool leftOn = sim.State(Limb.LeftFoot) == LimbState.Planted, rightOn = sim.State(Limb.RightFoot) == LimbState.Planted;
            float loaded = !rightOn || leftOn && sim.Force(Limb.LeftFoot).magnitude > sim.Force(Limb.RightFoot).magnitude ? left : right;
            if (leftOn || rightOn)
            {
                knees.Add(loaded);
                if (loaded < 75f) deep++;
            }
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                LimbState now = sim.State(limb);
                if (i >= 2 && before[i] == LimbState.Planted && now != LimbState.Planted)
                {
                    footMoves++;
                    if ((i == 2 ? right : left) < 120f) bentStep++;
                }
                if (i < 2 && before[i] != LimbState.Planted && now == LimbState.Planted && steps > 1)
                {
                    float strain = 0f;
                    for (int k = 0; k < 4; k++) strain = Mathf.Max(strain, sim.Use((Limb)k));
                    float feet = Mathf.Min(sim.Pose.Tip[2].y, sim.Pose.Tip[3].y);
                    grabs.Add(new Sample { Part = PartOf(sim.HoldOf(limb)), Limb = limb, Straighter = Mathf.Max(left, right), Loaded = loaded,
                        Hips = sim.Hips.y - feet, Strain = strain, Elbow = Elbow(sim, limb == Limb.LeftHand ? Limb.RightHand : Limb.LeftHand) });
                }
                before[i] = now;
            }
        });
        string text = $"{name}: bieg {report.RunSeconds:F1} s, łaska {report.GraceUsed:F2} s   kolano stojącej {Median(knees):F0}°, głęboki kucak {100f * deep / steps:F0}%   " +
            $"stopa rusza, gdy druga noga zgięta <120°: {bentStep}/{footMoves}\n   przy chwycie ręką: {Describe(grabs)}";
        if (parts)
            foreach (var part in grabs.GroupBy(s => s.Part))
                text += $"\n      {Parts[part.Key].Name,-11} {Describe(part.ToList())}";
        return text;
    }

    static string Describe(List<Sample> s) =>
        $"prostsza noga {Median(s.Select(x => x.Straighter)):F0}°, obciążona {Median(s.Select(x => x.Loaded)):F0}°, >130°: {100f * s.Count(x => x.Straighter > 130f) / s.Count:F0}%   " +
        $"biodra {Median(s.Select(x => x.Hips)) * 100f:F0} cm nad niższą stopą   łokieć {Median(s.Select(x => x.Elbow)):F0}°   wysiłek {Median(s.Select(x => x.Strain)):F2}   ({s.Count})";

    static int PartOf(int hold)
    {
        int row = hold / 4 - 1, part = 0;
        while (row >= Parts[part].Rows) row -= Parts[part++].Rows;
        return part;
    }

    static float Knee(ClimberSimulation sim, Limb limb) => Bend(sim, (int)limb);
    static float Elbow(ClimberSimulation sim, Limb limb) => Bend(sim, (int)limb);
    static float Bend(ClimberSimulation sim, int i) => Vector3.Angle(sim.Pose.Root[i] - sim.Pose.Middle[i], sim.Pose.End[i] - sim.Pose.Middle[i]);

    static float Median(IEnumerable<float> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        return sorted.Count == 0 ? 0f : sorted[sorted.Count / 2];
    }
}
