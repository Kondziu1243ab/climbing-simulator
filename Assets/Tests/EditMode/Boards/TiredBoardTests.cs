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
