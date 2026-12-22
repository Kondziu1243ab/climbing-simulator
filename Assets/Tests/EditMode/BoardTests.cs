using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Every board from BoardLayouts, climbed by AutoClimber at one second per move, without fatigue.</summary>
    public class BoardTests
    {
        // Two moments of the start: a lucky one must not decide the outcome.
        const int Starts = 2;

        static readonly Lazy<Dictionary<string, AutoClimberReport[]>> Reports = new Lazy<Dictionary<string, AutoClimberReport[]>>(() =>
        {
            var reports = BoardLayouts.All.ToDictionary(board => board.Name, _ => new AutoClimberReport[Starts]);
            var runs = from board in BoardLayouts.All from start in Enumerable.Range(0, Starts) select (board, start);
            Parallel.ForEach(runs, run => reports[run.board.Name][run.start] = AutoClimber.Climb(run.board, extraSteps: run.start));
            return reports;
        });

        static IEnumerable<string> Names => BoardLayouts.All.Select(board => board.Name);

        [TestCaseSource(nameof(Names))]
        public void ModelAscentEndsAsTheBoardPromises(string name)
        {
            foreach (AutoClimberReport report in Reports.Value[name])
            {
                TestContext.WriteLine($"{name,-4} {report}");
                Assert.That(report.ReachedTop, Is.EqualTo(!BoardLayouts.Get(name).Impossible), report.ToString());
            }
        }

        // Slopers are at their limit even in the best pose, so a slow hand falls. Tuned in plan 3.8.
        static readonly string[] TooHardForSlowHands = { "P5", "P5p" };

        static readonly Lazy<Dictionary<string, AutoClimberReport>> SlowReports = new Lazy<Dictionary<string, AutoClimberReport>>(() =>
            BoardLayouts.All.AsParallel().ToDictionary(board => board.Name, board => AutoClimber.Climb(board, airTime: 1f)));

        /// <summary>A person needs up to a second to find the hold. The default climber lets go at once and hides hard moves.</summary>
        [TestCaseSource(nameof(Names))]
        public void BoardCanBeClimbedWithASecondInTheAir(string name)
        {
            TestContext.WriteLine($"{name,-4} {SlowReports.Value[name]}");
            Assert.That(SlowReports.Value[name].ReachedTop, Is.EqualTo(!TooHardForSlowHands.Contains(name)));
        }

        [Test]
        public void TableOfAllBoards()
        {
            var table = new StringBuilder("Plansze, 1 s na ruch, bez zmęczenia:\n");
            foreach (string name in Names) table.AppendLine($"{name,-4} {Reports.Value[name][0]}");
            TestContext.WriteLine(table);
        }

        [Test]
        public void ParallelAndSingleRunsAgree() =>
            Assert.That(AutoClimber.Climb(BoardLayouts.Get("P9")).ToString(), Is.EqualTo(Reports.Value["P9"][0].ToString()));

        [Test]
        public void AutoClimberReportsAHoldOutOfReach()
        {
            BoardLayout board = BoardLayouts.Get("P9");
            var handFirst = new BoardLayout("test", "", 0f, board.Holds, new[] { board.Moves[2] });
            AutoClimberReport report = AutoClimber.Climb(handFirst);
            Assert.That(report.ReachedTop, Is.False);
            Assert.That(report.FirstMiss, Is.EqualTo(0));
        }

        [Test]
        public void MovesUseHoldsMadeForTheirLimb()
        {
            foreach (BoardLayout board in BoardLayouts.All)
            {
                List<HoldData> holds = board.Data();
                for (int i = 0; i < 4; i++)
                    if (board.Start[i] >= 0) Assert.That(holds[board.Start[i]].ForHands, Is.EqualTo(i < 2), $"{board.Name}, start {i}");
                foreach (ClimbMove move in board.Moves.Where(move => move.Hold >= 0))
                    Assert.That(holds[move.Hold].ForHands, Is.EqualTo(move.Limb <= Limb.RightHand), $"{board.Name}, hold {move.Hold}");
            }
        }

        [Test]
        public void PresetsMatchThePythonModel()
        {
            string source = File.ReadAllText(Path.Combine(Application.dataPath, "../docs/analiza/modele/effort_solver.py"));
            var names = new Dictionary<HoldKind, string>
            {
                [HoldKind.Jug] = "JUG", [HoldKind.Edge] = "EDGE", [HoldKind.SmallEdge] = "CRIMP", [HoldKind.Sloper] = "SLOPER",
                [HoldKind.Side] = "SIDE", [HoldKind.Foothold] = "FOOTHOLD", [HoldKind.Smear] = "SMEAR"
            };
            foreach (HoldKind kind in Enum.GetValues(typeof(HoldKind)))
            {
                Match line = Regex.Match(source, $@"(?m)^{names[kind]} = \(\(([^)]*)\), ([\d.]+), ([\d.]+)\)");
                Assert.That(line.Success, Is.True, $"{names[kind]} not found");
                float[] python = $"{line.Groups[1].Value},{line.Groups[2].Value},{line.Groups[3].Value}".Split(',')
                    .Select(number => float.Parse(number, CultureInfo.InvariantCulture)).ToArray();
                HoldData hold = HoldPresets.Get(kind);
                Assert.That(new[] { hold.Direction.x, hold.Direction.y, hold.Direction.z, hold.Friction, hold.Capacity },
                    Is.EqualTo(python).Within(1e-5f), kind.ToString());
            }
        }

        [Test]
        public void TurnedSideHoldPushesTheOtherWay()
        {
            Assert.That(new HoldPlacement(HoldKind.Side, 0f, 0f).ToData().Direction.x, Is.EqualTo(1f).Within(1e-5f));
            HoldData turned = new HoldPlacement(HoldKind.Side, 0f, 0f, 180f).ToData();
            Assert.That(turned.Direction.x, Is.EqualTo(-1f).Within(1e-5f));
            Assert.That(turned.Direction.z, Is.EqualTo(-0.3f).Within(1e-5f));
        }
    }
}
