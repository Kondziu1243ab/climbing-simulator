using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>A fall from every height of every board and wall ends on holds that carry the climber.</summary>
    [Category(Group.Boards)]
    public class ComebackBoardTests
    {
        [Test]
        public void EveryFallEndsOnHoldsThatCarry()
        {
            BoardLayout[] boards = BoardLayouts.All.Concat(Walls.All).ToArray();
            string[] results = boards.AsParallel().AsOrdered().Select(Fall).ToArray();
            TestContext.WriteLine(string.Join("\n", results));
            Assert.That(results.Where(result => result.Contains("WRONG")), Is.Empty);
            // The small boards are as high as the climber, so there a fall ends at the start.
            foreach (BoardLayout wall in Walls.All) Assert.That(results.Any(result => result.StartsWith(wall.Name) && result.Contains("lower")), wall.Name);
        }

        /// <summary>A fall costs time, but it is never the end of the race. Two players used to fall in the same place without end.</summary>
        [Test]
        public void EverybodyGetsToTheTopOfTheTrialWall()
        {
            VirtualPlayerReport[] climbs = PlayerStyle.PeopleWithMistakes.AsParallel().AsOrdered()
                .Select(player => VirtualPlayer.Climb(TrialWall.Layout, player.With(style => style.Falls = 5))).ToArray();
            TestContext.WriteLine(string.Join("\n", climbs.Select(climb => climb.ToString())));
            Assert.That(climbs.Where(climb => climb.Done < climb.Moves), Is.Empty);
            Assert.That(climbs.Sum(climb => climb.Falls), Is.GreaterThan(3), "mistakes on this wall lead to falls");
        }

        /// <summary>Climbs a board and lets go after every few moves.</summary>
        static string Fall(BoardLayout board)
        {
            string all = board.Name;
            ClimberSimulation sim = Create(board, new ClimberTuning()).Wait(1.5f);
            var player = new VirtualPlayer(board.Data(), board.Moves, new PlayerStyle { Falls = 6 });
            int starts = Holding(sim), falls = 0;
            for (int next = 0; !player.Done && falls < 4;)
            {
                if (player.Index < next || sim.Phase != ClimberPhase.Holding)
                {
                    player.Step(sim, Dt);
                    continue;
                }
                next += board.Moves.Count > 40 ? 10 : 4;
                falls++;
                float from = Vector3.Dot(sim.Hips, sim.Up);
                sim.Step(new ClimberInput { LetGo = true }, Dt);
                int steps = 0;
                for (; sim.Phase != ClimberPhase.Holding && steps < 1000; steps++) sim.Step(default, Dt);
                float lost = from - Vector3.Dot(sim.Hips, sim.Up);
                bool atStart = Enumerable.Range(0, 4).All(i => sim.HoldOf((Limb)i) == board.Start[i]);
                string where = atStart ? "start" : $"{lost:F2} m lower";
                if (Holding(sim) != starts) where += " WRONG: a limb holds nothing";
                if (steps != 250) where += $" WRONG: {steps} steps";
                if (!atStart && (lost < 0.95f || lost > 2f)) where += " WRONG height";
                int before = sim.FallCount;
                sim.Wait(5f);
                if (sim.FallCount != before) where += $" WRONG: falls again, {sim.Fall}";
                all += $"; {where}";
            }
            return all;
        }

        static int Holding(ClimberSimulation sim) => Enumerable.Range(0, 4).Count(i => sim.State((Limb)i) == LimbState.Planted);
    }
}
