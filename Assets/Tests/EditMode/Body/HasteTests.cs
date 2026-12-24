using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>What haste costs: a fresh grip is weak for a moment, and lost balance comes back slowly. The same as in test_boards.py.</summary>
    [Category(Group.Body)]
    public class HasteTests
    {
        [Test]
        public void FreshGripNeedsAMomentForItsFullStrength()
        {
            ClimberSimulation sim = Create("P1").Wait(1f);
            Assert.That(sim.Grip(Limb.RightHand), Is.EqualTo(1f), "at the start every grip is settled");
            sim.Hold(LiftRightHand, 10);
            for (int i = 0; sim.State(Limb.RightHand) != LimbState.Planted; i++)
            {
                Assert.That(i, Is.LessThan(100), "the hand comes back");
                sim.Step(default, Dt);
            }
            // The step of the grab has already added a little.
            Assert.That(sim.Grip(Limb.RightHand), Is.EqualTo(0.4f).Within(0.021f));
            Assert.That(sim.Grip(Limb.LeftHand), Is.EqualTo(1f), "the others are not touched");
            sim.Wait(0.14f);
            Assert.That(sim.Grip(Limb.RightHand), Is.EqualTo(0.7f).Within(0.021f));
            sim.Wait(0.16f);
            Assert.That(sim.Grip(Limb.RightHand), Is.EqualTo(1f));
        }

        /// <summary>Feet on the smooth wall and one hand on a gentle sloper: a settled hand holds the body, a fresh one does not.</summary>
        [Test]
        public void HandThatIsLeftAloneTooSoonLosesBalance()
        {
            float hasty = GraceAfterChangingHands(0f), patient = GraceAfterChangingHands(0.4f), settled = GraceAfterChangingHands(0f, 1f);
            TestContext.WriteLine($"grace used at once {hasty:F2} s, after 0.4 s {patient:F2} s, with a grip that is firm at once {settled:F2} s");
            Assert.That(hasty, Is.GreaterThan(patient + 0.1f));
            Assert.That(settled, Is.LessThan(hasty - 0.1f), "it is the fresh grip that costs");
        }

        static float GraceAfterChangingHands(float wait, float gripStart = 0.4f)
        {
            ClimberSimulation sim = AfterTakingTheHoldAgain(gripStart).Wait(wait);
            float before = sim.GraceUsed, most = 0f;
            for (int i = 0; i < 40; i++)
            {
                sim.Step(new ClimberInput { Selected = Limb.LeftHand }, Dt);
                most = Mathf.Max(most, sim.GraceUsed - before);
            }
            return most;
        }

        /// <summary>Hands on gentle slopers, feet on the smooth wall. The right hand has let go for a moment and has just taken its hold again.</summary>
        static ClimberSimulation AfterTakingTheHoldAgain(float gripStart)
        {
            var tuning = new ClimberTuning { fatigue = false, canFall = false, gripStart = gripStart };
            ClimberSimulation sim = Create(Station(HoldKind.SloperEasy, 0.25f, 1.5f, HoldKind.Smear), tuning: tuning).Wait(2f).Hold(LiftRightHand, 10);
            for (int i = 0; sim.State(Limb.RightHand) != LimbState.Planted; i++)
            {
                Assert.That(i, Is.LessThan(100), "the hand comes back");
                sim.Step(default, Dt);
            }
            return sim;
        }

        [Test]
        public void GraceGoesWithTheLackOfBalanceAndComesBackFourTimesSlower()
        {
            // Hand after hand at once takes some balance, and both hands together give it back.
            ClimberSimulation sim = AfterTakingTheHoldAgain(0.4f);
            int losing = 0, returning = 0;
            for (int i = 0; i < 250; i++)
            {
                float before = sim.GraceUsed;
                sim.Step(i < 30 ? new ClimberInput { Selected = Limb.LeftHand } : default, Dt);
                bool lacks = sim.Residual > 0.08f;
                if (lacks) losing++;
                else if (before > 0.01f) returning++;
                float expected = lacks ? before + Dt * Mathf.Min(sim.Residual / 0.08f, 1.5f) : Mathf.Max(0f, before - 0.25f * Dt);
                Assert.That(sim.GraceUsed, Is.EqualTo(expected).Within(1e-4f), $"step {i}");
            }
            TestContext.WriteLine($"{losing} steps without balance, {returning} steps of coming back, {sim.GraceUsed:F2} s used at the end");
            Assert.That(losing, Is.GreaterThan(10));
            Assert.That(returning, Is.GreaterThan(50));
        }

        /// <summary>On good holds a fast player has to win: haste costs only where a hold is close to its limit.</summary>
        [TestCase("P1"), TestCase("P2")]
        public void HasteIsFreeOnGoodHolds(string board)
        {
            VirtualPlayerReport report = VirtualPlayer.Climb(BoardLayouts.Get(board), new PlayerStyle { Pace = 0f, Settle = 0f }, new ClimberTuning());
            Assert.That(report.ReachedTop, Is.True, report.ToString());
            Assert.That(report.Seconds / report.Moves, Is.LessThan(0.35f), report.ToString());
            Assert.That(report.GraceUsed, Is.LessThan(0.1f), report.ToString());
        }

        /// <summary>Whoever presses anything at any moment stays below whoever looks where the holds are.</summary>
        [Test]
        public void PressingEverythingLeadsNowhere()
        {
            const float seconds = 20f;
            var heights = new float[8];
            Parallel.For(0, heights.Length, seed =>
            {
                var random = new System.Random(seed);
                ClimberSimulation sim = Create(TrialWall.Layout, new ClimberTuning()).Wait(1f);
                var input = new ClimberInput();
                for (int i = 0; i < seconds / Dt; i++)
                {
                    if (i % 10 == 0)
                    {
                        input.Selected = (Limb)random.Next(4);
                        input.Move = Quaternion.Euler(0f, 0f, random.Next(-60, 60)) * Vector2.up;
                    }
                    sim.Step(input, Dt);
                }
                heights[seed] = sim.Hips.y;
            });
            float player = 0f;
            VirtualPlayer.Climb(TrialWall.Layout, PlayerStyle.People[0], new ClimberTuning(), watch: sim => player = Mathf.Max(player, sim.Hips.y));
            TestContext.WriteLine($"hips after {seconds} s: {string.Join(", ", heights.Select(height => height.ToString("F1")))} m, a player gets to {player:F1} m");
            Assert.That(heights.Max(), Is.LessThan(0.6f * player));
        }
    }
}
