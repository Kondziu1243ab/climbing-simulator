using System.Threading.Tasks;
using NUnit.Framework;

namespace ClimbingSim.Core.Tests
{
    /// <summary>P3 against P1: the same jugs, but the feet stand on a smooth wall. Legs matter more than arms.</summary>
    [Category(Group.Boards)]
    public class SmearTests
    {
        [Test]
        public void HandsWorkMuchHarderOnSmears()
        {
            Ascent steps = Ascents.Get("P1", Tempo.Calm), smears = Ascents.Get("P3", Tempo.Calm);
            Assert.That(smears.HandUse, Is.GreaterThan(1.8f * steps.HandUse), $"P1 {steps}\nP3 {smears}");
        }

        [TestCase(0.7f), TestCase(1f), TestCase(1.3f)]
        public void TiredHandsLetGoOnSmearsButNotOnFootholds(float airTime)
        {
            VirtualPlayerReport steps = null, smears = null;
            Parallel.Invoke(() => steps = ClimbTiring("P1", airTime), () => smears = ClimbTiring("P3", airTime));
            TestContext.WriteLine($"P1 {steps}\nP3 {smears}");
            Assert.That(steps.ReachedTop, Is.True);
            Assert.That(steps.GraceUsed, Is.LessThan(0.05f));
            Assert.That(smears.FallMove + 1, Is.InRange(4, smears.Moves - 4));
        }

        static VirtualPlayerReport ClimbTiring(string name, float airTime) =>
            VirtualPlayer.Climb(BoardLayouts.Get(name), new PlayerStyle { Settle = 0.4f, AirTime = airTime }, new ClimberTuning());
    }
}
