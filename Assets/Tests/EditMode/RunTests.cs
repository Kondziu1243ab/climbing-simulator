using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The main mode: countdown, clock, touch of the button, and the wall itself (plan 2.10).</summary>
    public class RunTests
    {
        const float Dt = 0.01f;
        static readonly BoardLayout Wall = SpeedWall.Layout;

        // The run at a human pace is climbed twice, because everybody must get the same time for the same climbing.
        static readonly float[] AirTimes = { 0.6f, 0.6f, 1f };
        static readonly Lazy<AutoClimberReport[]> Ascents = new Lazy<AutoClimberReport[]>(() =>
        {
            var reports = new AutoClimberReport[AirTimes.Length];
            Parallel.For(0, reports.Length, i => reports[i] = AutoClimber.Climb(Wall, pace: 0f, airTime: AirTimes[i]));
            return reports;
        });

        [Test]
        public void HumanPaceReachesTheButtonInTwoToFiveMinutes()
        {
            AutoClimberReport report = Ascents.Value[0];
            TestContext.WriteLine($"{Run.Format(report.RunSeconds)}   {report}");
            Assert.That(report.ReachedTop, Is.True, report.ToString());
            Assert.That(report.RunSeconds, Is.InRange(120f, 300f));
        }

        [Test]
        public void SlowHandsAlsoReachTheButton() => Assert.That(Ascents.Value[2].ReachedTop, Is.True, Ascents.Value[2].ToString());

        [Test]
        public void SameClimbingGivesTheSameTime() =>
            Assert.That(Ascents.Value[1].RunSeconds, Is.EqualTo(Ascents.Value[0].RunSeconds));

        [Test]
        public void ButtonHeldDuringTheCountdownMovesTheHandOnlyAfterTheStart()
        {
            var climber = new Player(Vector2.zero);
            var held = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up };
            climber.Run.Begin();
            int steps = 0;
            while (climber.Run.State == RunState.Countdown)
            {
                climber.Step(held);
                steps++;
                Assert.That(climber.Simulation.ActiveLimb, Is.Null);
            }
            Assert.That(steps * Dt, Is.EqualTo(Run.CountdownSeconds).Within(Dt / 2f));
            Assert.That(climber.Run.Seconds, Is.Zero);
            climber.Step(held);
            Assert.That(climber.Simulation.ActiveLimb, Is.EqualTo(Limb.RightHand));
            Assert.That(climber.Run.Seconds, Is.EqualTo(Dt));
        }

        [Test]
        public void NothingMovesBeforeTheRunBegins()
        {
            var climber = new Player(Vector2.zero);
            for (int i = 0; i < 500; i++)
            {
                climber.Step(new ClimberInput { Selected = Limb.LeftHand, Move = Vector2.up });
                Assert.That(climber.Simulation.ActiveLimb, Is.Null);
            }
            Assert.That(climber.Run.State, Is.EqualTo(RunState.Ready));
        }

        [Test]
        public void ClockStopsInTheStepOfTheTouchAndStaysStopped()
        {
            // The button is 30 cm above the right hand of the start.
            var button = new Vector2(0.25f, 1.8f);
            var climber = new Player(button);
            climber.Start();
            var up = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up };
            int steps = 0;
            while (climber.Run.State == RunState.Running && steps < 300)
            {
                float before = Vector2.Distance(climber.Simulation.Tip(Limb.RightHand), button);
                climber.Step(up);
                steps++;
                bool touched = Vector2.Distance(climber.Simulation.Tip(Limb.RightHand), button) <= Player.Radius;
                Assert.That(climber.Run.State == RunState.Finished, Is.EqualTo(touched), $"step {steps}, {before:F3} m before it");
            }
            Assert.That(climber.Run.State, Is.EqualTo(RunState.Finished));
            Assert.That(climber.Run.Seconds, Is.EqualTo(steps * Dt).Within(1e-4f));

            float time = climber.Run.Seconds;
            for (int i = 0; i < 100; i++) climber.Step(default);
            Assert.That(climber.Run.Seconds, Is.EqualTo(time));
            Assert.That(Vector2.Distance(climber.Simulation.Tip(Limb.RightHand), button), Is.LessThan(Player.Radius + 0.02f), "the hand stays");
        }

        [Test]
        public void HandNextToTheButtonAndFeetOnItDoNotStopTheClock()
        {
            // 20 cm beside the path of the hand, and exactly on the hold of the right foot.
            foreach (Vector2 button in new[] { new Vector2(0.45f, 1.8f), new Vector2(0.2f, 0.1f) })
            {
                var climber = new Player(button);
                climber.Start();
                for (int i = 0; i < 100; i++) climber.Step(new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up * 0.5f });
                Assert.That(climber.Run.State, Is.EqualTo(RunState.Running), button.ToString());
            }
        }

        [Test]
        public void EveryChangeOfStateIsAnnouncedOnce()
        {
            var climber = new Player(new Vector2(0.25f, 1.8f));
            var seen = new List<RunState>();
            climber.Run.Changed += seen.Add;
            climber.Start();
            for (int i = 0; i < 300; i++) climber.Step(new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up });
            climber.Run.Begin();
            Assert.That(climber.Run.Seconds, Is.Zero);
            Assert.That(seen, Is.EqualTo(new[] { RunState.Countdown, RunState.Running, RunState.Finished, RunState.Countdown }));
        }

        /// <summary>A stretched limb is exactly at its limit, so without a tolerance the last digit decided (90 of 6937 presses).</summary>
        [Test]
        public void PressingAButtonNeverPutsTheOwnHoldOutOfReach()
        {
            string[] boards = { "P6", "P6k", "P7", "P1" };
            var misses = new int[boards.Length];
            Parallel.For(0, boards.Length, k =>
            {
                BoardLayout board = BoardLayouts.Get(boards[k]);
                var random = new System.Random(k);
                var climber = new ClimberSimulation(board.Data(), board.Start, board.Up, new ClimberTuning());
                void Hold(ClimberInput input, int steps) { for (int i = 0; i < steps; i++) climber.Step(input, Dt); }
                for (int round = 0; round < 25; round++)
                {
                    float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                    Hold(new ClimberInput { Selected = (Limb)random.Next(4), Move = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) }, random.Next(20, 80));
                    Hold(default, 30);
                    for (Limb limb = Limb.LeftHand; limb <= Limb.RightFoot; limb++)
                    {
                        if (climber.State(limb) != LimbState.Planted) continue;
                        int own = climber.HoldOf(limb);
                        Hold(new ClimberInput { Selected = limb }, 1);
                        if (climber.ActiveLimb == limb && climber.Candidate != own) misses[k]++;
                        Hold(default, 25);
                    }
                }
            });
            Assert.That(misses, Is.All.Zero);
        }

        [TestCase(0f, "0:00,00"), TestCase(59.996f, "1:00,00"), TestCase(161.38f, "2:41,38"), TestCase(605.07f, "10:05,07")]
        public void TimeIsShownInHundredths(float seconds, string text) => Assert.That(Run.Format(seconds), Is.EqualTo(text));

        [Test]
        public void WallHasRoomForTheClimberAndItsButton()
        {
            Assert.That(Wall.Overhang, Is.Zero);
            Assert.That(Wall.Finish.Value.Position, Is.EqualTo(new Vector2(0f, SpeedWall.Height)));
            Assert.That(Wall.Holds.Max(hold => Mathf.Abs(hold.Position.x)), Is.LessThan(Wall.Width / 2f - 0.1f));
            for (int i = 0; i < Wall.Holds.Count; i++)
                for (int k = 0; k < i; k++)
                {
                    Vector2 between = Wall.Holds[i].Position - Wall.Holds[k].Position;
                    Assert.That(Mathf.Max(Mathf.Abs(between.x), Mathf.Abs(between.y)), Is.GreaterThan(0.12f), $"holds {k} and {i} overlap");
                }
            List<HoldData> holds = Wall.Data();
            foreach (ClimbMove move in Wall.Moves.Where(move => move.Hold >= 0))
                Assert.That(holds[move.Hold].ForHands, Is.EqualTo(move.Limb <= Limb.RightHand), $"hold {move.Hold}");
        }

        /// <summary>A climber on P1 with a referee.</summary>
        sealed class Player
        {
            public const float Radius = 0.1f;
            public readonly ClimberSimulation Simulation;
            public readonly Run Run;

            public Player(Vector2 button)
            {
                BoardLayout board = BoardLayouts.Get("P1");
                Simulation = new ClimberSimulation(board.Data(), board.Start, board.Up, new ClimberTuning());
                Run = new Run(new FinishButton(button, Radius));
            }

            public void Start()
            {
                Run.Begin();
                while (Run.State == RunState.Countdown) Step(default);
            }

            public void Step(ClimberInput input)
            {
                Simulation.Step(Run.Filter(input), Dt);
                Run.Step(Simulation, Dt);
            }
        }
    }
}
