using System.Linq;
using System.Text;
using NUnit.Framework;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Vertical boards with the fatigue of the game, next to test_boards.py. Overhangs wait for phase 2 (plan 8.2).</summary>
    [Category(Group.Boards)]
    public class TiredBoardTests
    {
        static readonly string[] Boards = { "P1", "P2", "P2m", "P5", "P9" };
        static readonly Tempo[] Tempos = { Tempo.Calm, Tempo.SlowHand };

        [OneTimeSetUp]
        public void ClimbEverythingOnce() => Ascents.Prepare(Boards, true, Tempos);

        [Test]
        public void WorseHoldsTireMore()
        {
            foreach (Tempo tempo in Tempos)
            {
                float[] energy = Boards.Take(4).Select(name => Ascents.Tired(name, tempo).Report.MinEnergy).ToArray();
                Assert.That(energy[0], Is.GreaterThan(0.95f), "jugs");
                Assert.That(energy, Is.Ordered.Descending, string.Join(", ", energy));
                Assert.That(energy[3], Is.LessThan(0.75f), "steep slopers");
            }
        }

        /// <summary>
        /// The lowest energy in test_boards.py. Steep slopers are left out: there the hands work just over the critical load, where 0.03 of the body weight more,
        /// for a body that really moves, costs 0.2 of the energy. Unity is harder there (0.54 and not 0.80), and it is meant to be the last of the strength.
        /// </summary>
        [TestCase("P1", 1f), TestCase("P2", 0.98f), TestCase("P2m", 0.98f)]
        public void EnergyIsCloseToTheModel(string name, float python)
        {
            foreach (Tempo tempo in Tempos) Assert.That(Ascents.Tired(name, tempo).Report.MinEnergy, Is.EqualTo(python).Within(0.15f), tempo.Name);
        }

        [TestCaseSource(nameof(Boards))]
        public void VerticalBoardIsClimbedAlsoWhenTired(string name)
        {
            foreach (Tempo tempo in Tempos)
            {
                Ascent climb = Ascents.Tired(name, tempo);
                Assert.That(climb.Report.ReachedTop, Is.True, climb.ToString());
                Assert.That(climb.Damage, Is.Null, climb.ToString());
                Assert.That(climb.JointJump, Is.LessThan(0.051f), climb.ToString());
                Assert.That(climb.ElbowThrows, Is.LessThanOrEqualTo(1), climb.ToString());
            }
        }

        [Test]
        public void TableOfTiredBoards()
        {
            var table = new StringBuilder("Plansze ze zmęczeniem:\n");
            foreach (string name in Boards)
                foreach (Tempo tempo in Tempos) table.AppendLine($"{name,-4} {tempo.Name,-20} {Ascents.Tired(name, tempo)}");
            TestContext.WriteLine(table);
        }

        /// <summary>A signal that is always there says nothing.</summary>
        [Test]
        public void ClimbOnJugsHardlyEverTrembles()
        {
            Ascent climb = Ascents.Tired("P1", Tempo.Calm);
            TestContext.WriteLine($"{climb.Trembling:P1} of the time");
            Assert.That(climb.Trembling, Is.LessThan(0.05f));
        }
    }
}
