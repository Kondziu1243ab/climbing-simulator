using System.Linq;
using NUnit.Framework;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The wall for trying fatigue and falls (plan 3.10): resting has to decide, and nothing else.</summary>
    [Category(Group.Wall)]
    public class TrialWallTests
    {
        static readonly BoardLayout Wall = TrialWall.Layout;
        static readonly BoardLayout WithoutRest = new BoardLayout("test", "", 0f, Wall.Holds, Wall.Moves.Where(move => move.RestSeconds == 0f).ToList(),
            width: Wall.Width, finish: Wall.Finish);
        /// <summary>Moves of the smooth part: twelve in rows 7 to 9, after the rest. The hand after it still hangs above smooth feet.</summary>
        const int SmoothFrom = 24, SmoothTo = 38;

        static readonly Tempo[] Tempos = { Tempo.FastRace, Tempo.Race, Tempo.SlowRace };

        [OneTimeSetUp]
        public void ClimbTheWallOnce() => Ascents.Prepare(new[] { Wall.Name }, true, Tempos);

        [Test]
        public void WhoRestsReachesTheTopAtEveryPace()
        {
            foreach (Tempo tempo in Tempos)
            {
                Ascent climb = Ascents.Tired(Wall.Name, tempo);
                TestContext.WriteLine($"{tempo.Name}: {climb}");
                Assert.That(climb.Report.ReachedTop, Is.True, climb.ToString());
                Assert.That(climb.Report.MinEnergy, Is.LessThan(0.8f), "the wall has to tire");
                Assert.That(climb.Report.RunSeconds, Is.LessThan(70f), "a trial has to be short");
                Assert.That(climb.Damage, Is.Null, climb.ToString());
                Assert.That(climb.JointJump, Is.LessThan(0.051f), climb.ToString());
                // Straight up between jugs and slopers there is no reason to hold an elbow over the chest or the head.
                Assert.That(climb.ElbowAcross, Is.LessThan(0.3f), climb.ToString());
            }
        }

        [Test]
        public void WhoDoesNotRestLosesBalanceOnTheSmoothPart()
        {
            foreach (Tempo tempo in Tempos)
            {
                VirtualPlayerReport report = VirtualPlayer.Climb(WithoutRest, tempo.Style, new ClimberTuning());
                Assert.That(report.FallMove, Is.InRange(SmoothFrom, SmoothTo), $"{tempo.Name}: {report}");
            }
        }

        /// <summary>A hand that lets go right after the other one has taken its hold leaves the body on a fresh grip.</summary>
        [Test]
        public void HandAfterHandInAHurryCostsBalanceOnTheSmoothPart()
        {
            var hasty = new[] { 3, 4 }.Select(person => PlayerStyle.People[person].With(style => style.Order = MoveOrder.HandsFirst)).ToArray();
            VirtualPlayerReport[] fresh = Climb(hasty, new ClimberTuning()), firm = Climb(hasty, new ClimberTuning { gripStart = 1f });
            for (int i = 0; i < hasty.Length; i++)
            {
                TestContext.WriteLine($"{fresh[i]}   |   firm at once: {firm[i]}");
                // Hand after hand: both hands of the next row go up while the feet are still on the smooth wall.
                Assert.That(fresh[i].FallMove, Is.InRange(SmoothFrom, SmoothTo), fresh[i].ToString());
                Assert.That(firm[i].FallMove, Is.LessThan(0), firm[i].ToString());
            }
        }

        static VirtualPlayerReport[] Climb(PlayerStyle[] players, ClimberTuning tuning) =>
            players.AsParallel().AsOrdered().Select(player => VirtualPlayer.Climb(WithoutRest, player, tuning)).ToArray();

        [Test]
        public void ItIsFatigueThatDecides()
        {
            VirtualPlayerReport report = VirtualPlayer.Climb(WithoutRest, Tempo.Race.Style, Rested);
            Assert.That(report.ReachedTop, Is.True, report.ToString());
            Assert.That(report.GraceUsed, Is.LessThan(0.1f));
        }
    }
}
