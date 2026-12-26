using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The main mode: countdown, clock, touch of the button, and the wall itself (plan 2.10).</summary>
    [Category(Group.Wall)]
    public class RunTests
    {
        static readonly BoardLayout Wall = SpeedWall.Layout;

        static readonly Tempo[] Tempos = { Tempo.Race, Tempo.SlowRace };

        [OneTimeSetUp]
        public void ClimbTheWallOnce() => Ascents.Prepare(new[] { Wall.Name }, Tempos);

        static Ascent Climb(Tempo tempo) => Ascents.Get(Wall.Name, tempo);

        [Test]
        public void HumanPaceReachesTheButtonInTwoToFiveMinutes()
        {
            VirtualPlayerReport report = Climb(Tempo.Race).Report;
            TestContext.WriteLine($"{Run.Format(report.RunSeconds)}   {report}");
            Assert.That(report.ReachedTop, Is.True, report.ToString());
            Assert.That(report.RunSeconds, Is.InRange(120f, 300f));
        }

        [Test]
        public void SlowHandsAlsoReachTheButton() => Assert.That(Climb(Tempo.SlowRace).Report.ReachedTop, Is.True, Climb(Tempo.SlowRace).ToString());

        [Test]
        public void BodyStaysWholeAndItsJointsDoNotJump()
        {
            foreach (Ascent climb in Tempos.Select(Climb))
            {
                TestContext.WriteLine(climb);
                Assert.That(climb.Damage, Is.Null);
                Assert.That(climb.BadJoint, Is.Null, climb.ToString());
                Assert.That(climb.JointJump, Is.LessThan(0.05f), climb.ToString());
                Assert.That(climb.ElbowThrows, Is.LessThanOrEqualTo(1), climb.ToString());
                Assert.That(climb.ElbowToTorso, Is.GreaterThan(0.13f), "elbow inside the torso");
            }
        }

        /// <summary>The owner saw a spider: a bent leg next to a bent leg (C11). The leg has to straighten before the hand goes higher.</summary>
        [Test]
        public void LegsPushTheBodyUpBeforeAHandGrabs()
        {
            foreach (Tempo tempo in Tempos)
            {
                TestContext.WriteLine($"{tempo.Name}: {Climb(tempo).KneeAtGrab:F0}°");
                Assert.That(Climb(tempo).KneeAtGrab, Is.GreaterThan(130f), tempo.Name);
            }
        }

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

        /// <summary>Next to the shoulder the hand comes off the wall, and the button has to work there too.</summary>
        [Test]
        public void ButtonNextToTheShoulderStopsTheClock()
        {
            Vector3 shoulder = new Player(Vector2.zero).Simulation.Pose.Root[(int)Limb.RightHand];
            var button = new Vector2(shoulder.x, shoulder.y - 0.13f);
            var climber = new Player(button);
            climber.Start();
            Assert.That(climber.Run.State, Is.EqualTo(RunState.Running), "the hand must not touch it at once");
            for (int i = 0; i < 100 && climber.Run.State == RunState.Running; i++)
            {
                Vector2 way = button - (Vector2)climber.Simulation.Aim;
                climber.Step(new ClimberInput { Selected = Limb.RightHand, Move = i == 0 ? Vector2.zero : Vector2.ClampMagnitude(way * 12f, 1f) });
            }
            Assert.That(climber.Run.State, Is.EqualTo(RunState.Finished), $"hand at {climber.Simulation.Tip(Limb.RightHand):F3}, button at {button:F3}");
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

        [TestCase(0f, "0:00,00"), TestCase(59.996f, "1:00,00"), TestCase(161.38f, "2:41,38"), TestCase(605.07f, "10:05,07")]
        public void TimeIsShownInHundredths(float seconds, string text) => Assert.That(Run.Format(seconds), Is.EqualTo(text));

        static IEnumerable<string> WallNames => Walls.All.Select(wall => wall.Name);

        /// <summary>The name is also the scene and the key of the best time.</summary>
        [Test]
        public void NoTwoWallsOrBoardsHaveTheSameName() =>
            Assert.That(WallNames.Concat(BoardLayouts.All.Select(board => board.Name)).Concat(HoldLab.Boards.Select(board => board.Name)), Is.Unique);

        [TestCaseSource(nameof(WallNames))]
        public void WallHasRoomForTheClimberAndItsButton(string name)
        {
            BoardLayout wall = Walls.Get(name);
            Assert.That(wall.Overhang, Is.Zero);
            Assert.That(wall.Finish.HasValue, Is.True);
            Assert.That(wall.Finish.Value.Position.y, Is.GreaterThan(wall.Holds.Max(hold => hold.Position.y)), "the button is the last thing on the wall");
            Assert.That(wall.Holds.Max(hold => Mathf.Abs(hold.Position.x)), Is.LessThan(wall.Width / 2f - 0.1f));
            for (int i = 0; i < wall.Holds.Count; i++)
                for (int k = 0; k < i; k++)
                {
                    Vector2 between = wall.Holds[i].Position - wall.Holds[k].Position;
                    Assert.That(Mathf.Max(Mathf.Abs(between.x), Mathf.Abs(between.y)), Is.GreaterThan(0.12f), $"holds {k} and {i} overlap");
                }
            List<HoldData> holds = wall.Data();
            foreach (ClimbMove move in wall.Moves.Where(move => move.Hold >= 0))
                Assert.That(holds[move.Hold].IsFor(move.Limb), $"hold {move.Hold}");
        }

        /// <summary>The rope catches the climber, the clock goes on, and the player climbs the same metres again.</summary>
        [Test]
        public void FallCostsTimeButDoesNotEndTheRun()
        {
            PlayerStyle person = PlayerStyle.PeopleWithMistakes[7];
            VirtualPlayerReport once = VirtualPlayer.Climb(TrialWall.Layout, person), again = VirtualPlayer.Climb(TrialWall.Layout, person.With(style => style.Falls = 5));
            TestContext.WriteLine($"{once}\n{again}");
            Assert.That(once.RunSeconds, Is.LessThan(0f));
            Assert.That(again.RunSeconds, Is.GreaterThan(0f), "touches the button");
            Assert.That(again.Falls, Is.InRange(1, 5));
            Assert.That(again.Done, Is.EqualTo(again.Moves), "moves made twice count once");
            Assert.That(again.RunSeconds, Is.GreaterThan(once.Seconds + 2.5f));
            Assert.That(again.ReachedTop, Is.False, "that is only for a climb without a fall");
        }

        [Test]
        public void HandThatFallsPastTheButtonDoesNotStopTheClock()
        {
            Player Falling(Vector2 button) => new Player(button, Create(Station(HoldKind.Edge, 0.25f, 1.5f, HoldKind.Smear), tuning: new ClimberTuning { rope = false }));
            var hanging = new ClimberInput { Selected = Limb.RightHand };
            var first = Falling(new Vector2(5f, 0f));
            first.Start();
            for (int i = 0; i < 300 && first.Simulation.Phase != ClimberPhase.Falling; i++) first.Step(hanging);
            for (int i = 0; i < 25; i++) first.Step(hanging);

            var second = Falling(first.Simulation.Tip(Limb.LeftHand));
            second.Start();
            int passed = 0;
            for (int i = 0; i < 400; i++)
            {
                second.Step(hanging);
                if (second.Touches(Limb.LeftHand)) passed++;
                Assert.That(second.Run.State, Is.EqualTo(RunState.Running), $"step {i}, {second.Simulation.Phase}");
            }
            Assert.That(second.Simulation.Phase, Is.EqualTo(ClimberPhase.Falling));
            Assert.That(passed, Is.GreaterThan(0), "the hand never came near the button");
        }

        /// <summary>A climber on P1, or somewhere else, with a referee.</summary>
        sealed class Player
        {
            public const float Radius = 0.1f;
            public readonly ClimberSimulation Simulation;
            public readonly Run Run;
            readonly FinishButton finish;

            public Player(Vector2 button, ClimberSimulation climber = null)
            {
                Simulation = climber ?? Create("P1");
                finish = new FinishButton(button, Radius);
                Run = new Run(finish);
            }

            public bool Touches(Limb hand) => finish.IsTouchedBy(Simulation.Tip(hand));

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
