using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>
    /// Groups of tests. The first two run after every change, the group of the topic after a finished piece, all of them before a commit
    /// (docs/development/physics/jak-testowac.md).
    /// </summary>
    static class Group
    {
        public const string Solver = "Solver", Body = "Body", Holds = "Holds", Boards = "Boards", Wall = "Wall", Scene = "Scene";
        public static readonly string[] All = { Solver, Body, Holds, Boards, Wall, Scene };
    }

    /// <summary>Short words for what almost every test does with a climber.</summary>
    static class TestClimb
    {
        public const float Dt = 0.01f;
        /// <summary>Degrees that a person can reach. Not read from the code: such a test would accept any limit.</summary>
        const float MaxWristBend = 80f;
        /// <summary>As thick as in the picture. For a moment an arm may touch the wall, but not go into it.</summary>
        const float ArmRadius = 0.035f;
        public static readonly ClimberInput LiftRightHand = new ClimberInput { Selected = Limb.RightHand };

        /// <summary>
        /// Without fatigue and falls: a test of a hold, a pose or a board looks at one thing at a time, and the result must not depend on how long it waits.
        /// A report still tells when the climber would have fallen. Fatigue and falls have their own tests, which take the tuning of the game.
        /// </summary>
        public static ClimberTuning Rested => new ClimberTuning { fatigue = false, canFall = false };

        public static ClimberSimulation Create(BoardLayout board, ClimberTuning tuning = null) =>
            new ClimberSimulation(board.Data(), board.Start, board.Up, tuning ?? Rested);

        public static ClimberSimulation Create(string board, ClimberTuning tuning = null) => Create(BoardLayouts.Get(board), tuning);

        public static ClimberSimulation Create(List<HoldData> holds, float overhang = 0f, int[] start = null, ClimberTuning tuning = null) =>
            new ClimberSimulation(holds, start ?? new[] { 0, 1, 2, 3 }, Quaternion.Euler(-overhang, 0f, 0f) * Vector3.up, tuning ?? Rested);

        /// <summary>Two holds for the hands above two for the feet: the simplest place to rest.</summary>
        public static List<HoldData> Station(HoldPlacement left, HoldPlacement right, HoldKind foot = HoldKind.Foothold, float footX = 0.2f) =>
            new[] { left, right, new HoldPlacement(foot, -footX, 0.1f), new HoldPlacement(foot, footX, 0.1f) }.Select(hold => hold.ToData()).ToList();

        public static List<HoldData> Station(HoldKind hand, float x, float height, HoldKind foot = HoldKind.Foothold) =>
            Station(new HoldPlacement(hand, -x, height), new HoldPlacement(hand, x, height), foot, x);

        public static ClimberSimulation Hold(this ClimberSimulation sim, ClimberInput input, int steps, Action check = null)
        {
            for (int i = 0; i < steps; i++)
            {
                sim.Step(input, Dt);
                check?.Invoke();
            }
            return sim;
        }

        public static ClimberSimulation Wait(this ClimberSimulation sim, float seconds, Action check = null) =>
            sim.Hold(default, Mathf.RoundToInt(seconds / Dt), check);

        public static bool MoveTo(this ClimberSimulation sim, List<HoldData> holds, Limb limb, int target, Action check = null)
        {
            var climber = new VirtualPlayer(holds, new[] { new ClimbMove(limb, target) }, new PlayerStyle { Pace = 0f, Settle = 0.5f, Limit = 3f });
            while (!climber.Done)
            {
                climber.Step(sim, Dt);
                check?.Invoke();
            }
            return climber.Report.Done == 1;
        }

        /// <summary>Angle inside an elbow or a knee. A straight limb has 180 degrees.</summary>
        public static float Bend(this ClimberSimulation sim, Limb limb)
        {
            int i = (int)limb;
            return Vector3.Angle(sim.Pose.Root[i] - sim.Pose.Middle[i], sim.Pose.End[i] - sim.Pose.Middle[i]);
        }

        /// <summary>0 when the hand goes on straight from the forearm.</summary>
        public static float WristBend(this ClimberSimulation sim, Limb hand) =>
            Vector3.Angle(sim.Pose.End[(int)hand] - sim.Pose.Middle[(int)hand], sim.Pose.Tip[(int)hand] - sim.Pose.End[(int)hand]);

        public static float HandUse(this ClimberSimulation sim) => Mathf.Max(sim.Use(Limb.LeftHand), sim.Use(Limb.RightHand));

        /// <summary>What is wrong with the body, or null. A text, because climbs are recorded in parallel, outside of a test.</summary>
        public static string Damage(this ClimberSimulation sim, IReadOnlyList<HoldData> holds)
        {
            SkeletonPose pose = sim.Pose;
            if (float.IsNaN(sim.Hips.sqrMagnitude)) return "the hips are nowhere";
            if (sim.Hips.z < BodyModel.MinWallDistance - 0.01f || sim.Hips.z > BodyModel.MaxWallDistance + 0.01f) return $"hips {sim.Hips.z:F2} m from the wall";
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                bool hand = i < 2;
                if (IsNot(pose.Root[i], pose.Middle[i], hand ? 0.28f : 0.42f)) return $"{limb}: length of the upper bone";
                if (IsNot(pose.Middle[i], pose.End[i], hand ? 0.27f : 0.43f)) return $"{limb}: length of the lower bone";
                if (IsNot(pose.End[i], pose.Tip[i], hand ? 0.10f : 0.09f)) return $"{limb}: length of the hand or foot";
                // Two hands on one hold keep to its sides.
                float aside = sim.State(limb) == LimbState.Planted && holds[sim.HoldOf(limb)].TwoHands ? 0.04f : 0f;
                if (sim.State(limb) == LimbState.Planted && Vector3.Distance(pose.Tip[i], holds[sim.HoldOf(limb)].Position) > aside + 0.001f) return $"{limb} slipped off its hold";
            }
            return null;
        }

        /// <summary>A wrist, an elbow or a knee that bends too far or goes into the wall, or null.</summary>
        public static string BadJoint(this ClimberSimulation sim)
        {
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                float bend = sim.Bend(limb), toWall = sim.Pose.Middle[i].z;
                if (bend < (i < 2 ? BodyModel.MinElbowAngle : BodyModel.MinKneeAngle) - 1f) return $"{limb} bends too far: {bend:F0} degrees";
                if (toWall < ArmRadius - 0.005f) return $"{limb}: joint {toWall * 100f:F1} cm from the wall";
                if (i < 2 && sim.WristBend(limb) > MaxWristBend + 1f) return $"{limb}: wrist bent by {sim.WristBend(limb):F0} degrees";
            }
            return null;
        }

        static bool IsNot(Vector3 a, Vector3 b, float length) => Mathf.Abs(Vector3.Distance(a, b) - length) > 0.003f;

        public static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b) =>
            Vector3.Distance(point, a + (b - a) * Mathf.Clamp01(Vector3.Dot(point - a, b - a) / (b - a).sqrMagnitude));
    }
}
