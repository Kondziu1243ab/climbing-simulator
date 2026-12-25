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

        /// <summary>Many paces, because one climb close to the limit goes either way after any small change of the physics.</summary>
        [Test]
        public void WhoDoesNotRestLosesBalanceOnTheSmoothPart()
        {
            var paces = new[] { 0.2f, 0.25f, 0.3f, 0.35f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 1f }.Select(air => new PlayerStyle { Pace = 0f, AirTime = air }).ToArray();
            VirtualPlayerReport[] tired = Climb(WithoutRest, paces, new ClimberTuning()), rested = Climb(Wall, paces, new ClimberTuning());
            foreach (VirtualPlayerReport report in tired) TestContext.WriteLine(report);
            Assert.That(rested.Count(report => report.ReachedTop), Is.EqualTo(paces.Length));
            Assert.That(tired.Count(report => !report.ReachedTop), Is.GreaterThanOrEqualTo(7), "of ten");
            Assert.That(tired.Where(report => !report.ReachedTop).Select(report => report.FallMove), Is.All.InRange(SmoothFrom, SmoothTo));
        }

        /// <summary>A hand that lets go right after the other one has taken its hold leaves the body on a fresh grip.</summary>
        [Test]
        public void HandAfterHandInAHurryCostsBalanceOnTheSmoothPart()
        {
            // Hand after hand: both hands of the next row go up while the feet are still on the smooth wall.
            PlayerStyle[] hasty = new[] { 0, 3, 4, 5, 6 }.Select(person => PlayerStyle.People[person].With(style => style.Order = MoveOrder.HandsFirst)).ToArray();
            VirtualPlayerReport[] falls = Climb(WithoutRest, hasty, new ClimberTuning()).Where(report => !report.ReachedTop).ToArray();
            Assert.That(falls.Length, Is.GreaterThanOrEqualTo(3), "of five");
            // With the hands first the feet leave the smooth part one move later.
            Assert.That(falls.Select(report => report.FallMove), Is.All.InRange(SmoothFrom, SmoothTo + 1));

            // Tired thighs cost balance too, with any grip. Without them only the grip is different.
            float fresh = SecondsOutOfBalance(hasty, new ClimberTuning { canFall = false, kneeStrength = 1000f }),
                firm = SecondsOutOfBalance(hasty, new ClimberTuning { canFall = false, kneeStrength = 1000f, gripStart = 1f });
            TestContext.WriteLine($"{falls.Length} falls, out of balance {fresh:F1} s, with grips that are firm at once {firm:F1} s");
            Assert.That(fresh, Is.GreaterThan(firm * 1.2f));
        }

        static float SecondsOutOfBalance(PlayerStyle[] players, ClimberTuning tuning) => players.AsParallel().Sum(player =>
        {
            int steps = 0;
            VirtualPlayer.Climb(WithoutRest, player, tuning, watch: sim => steps += sim.Residual > tuning.residualTolerance ? 1 : 0);
            return steps * Dt;
        });

        static VirtualPlayerReport[] Climb(BoardLayout wall, PlayerStyle[] players, ClimberTuning tuning) =>
            players.AsParallel().AsOrdered().Select(player => VirtualPlayer.Climb(wall, player, tuning)).ToArray();

        [Test]
        public void ItIsFatigueThatDecides()
        {
            VirtualPlayerReport report = VirtualPlayer.Climb(WithoutRest, Tempo.Race.Style, Rested);
            Assert.That(report.ReachedTop, Is.True, report.ToString());
            Assert.That(report.GraceUsed, Is.LessThan(0.1f));
        }
    }
}
