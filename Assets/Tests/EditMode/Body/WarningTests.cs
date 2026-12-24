using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The player sees that a limb is tired and that the body is about to fall, early enough to do something (plan 3.2).</summary>
    [Category(Group.Body)]
    public class WarningTests
    {
        /// <summary>A signal that everybody notices.</summary>
        const float Clear = 0.3f;

        /// <summary>A climber with the tuning of the game, so also with fatigue.</summary>
        static (ClimberSimulation Sim, ClimberFeedback Feedback) Climber(HoldKind hand, HoldKind foot, ClimberTuning tuning = null)
        {
            var climber = (Sim: Create(Station(hand, 0.25f, 1.5f, foot), tuning: tuning ?? new ClimberTuning()), Feedback: new ClimberFeedback());
            Step(climber, default, 100);
            return climber;
        }

        static void Step((ClimberSimulation Sim, ClimberFeedback Feedback) climber, ClimberInput input, int steps = 1)
        {
            for (int i = 0; i < steps; i++)
            {
                climber.Sim.Step(input, Dt);
                climber.Feedback.Step(climber.Sim, Dt);
            }
        }

        static float Strongest(ClimberFeedback feedback)
        {
            float strongest = 0f;
            for (int i = 0; i < 4; i++) strongest = Mathf.Max(strongest, feedback.Tremble((Limb)i));
            return strongest;
        }

        /// <summary>Lifts the right hand and waits. Seconds from the clear signal to the fall, without a break in the signal.</summary>
        static float Warning(HoldKind hand, HoldKind foot)
        {
            var climber = Climber(hand, foot);
            int first = -1, step = 0;
            for (; climber.Sim.GraceUsed <= climber.Sim.Tuning.grace; step++)
            {
                Assert.That(step, Is.LessThan(3000), "this climber never falls");
                Step(climber, LiftRightHand);
                bool warns = Strongest(climber.Feedback) >= Clear || climber.Feedback.Sway >= Clear || climber.Feedback.Losing >= Clear;
                if (!warns) first = -1;
                else if (first < 0) first = step;
            }
            Assert.That(climber.Feedback.Losing, Is.EqualTo(1f), "the last signal is full when the climber falls");
            Assert.That(first, Is.GreaterThanOrEqualTo(0), "no warning at all");
            return (step - first) * Dt;
        }

        [TestCase(HoldKind.Jug, HoldKind.Smear), TestCase(HoldKind.Sloper, HoldKind.Foothold), TestCase(HoldKind.Sloper, HoldKind.SmallFoothold)]
        public void TiringHandWarnsLongBeforeTheFall(HoldKind hand, HoldKind foot)
        {
            float warning = Warning(hand, foot);
            TestContext.WriteLine($"{warning:F2} s");
            Assert.That(warning, Is.GreaterThan(1.5f));
        }

        /// <summary>One hand on a hold that cannot carry the body over smooth feet: the balance is gone at once.</summary>
        [TestCase(HoldKind.Edge, HoldKind.Smear), TestCase(HoldKind.Sloper, HoldKind.Smear)]
        public void SuddenMistakeLeavesTimeToAnswer(HoldKind hand, HoldKind foot)
        {
            float warning = Warning(hand, foot);
            TestContext.WriteLine($"{warning:F2} s");
            Assert.That(warning, Is.InRange(0.6f, 1.5f), "more would not be a sudden mistake");
        }

        /// <summary>A lifted hand hovers in front of its hold. Unless it drops, nobody sees that it carries nothing (owner, puzzles 4 and 5).</summary>
        [TestCase(Limb.RightHand), TestCase(Limb.LeftFoot)]
        public void LiftedLimbDropsOffItsHoldUntilItGoesSomewhere(Limb limb)
        {
            var climber = Climber(HoldKind.Jug, HoldKind.Foothold);
            Vector3 hold = climber.Sim.Tip(limb);
            Assert.That(climber.Feedback.Loose(limb), Is.Zero);
            Step(climber, new ClimberInput { Selected = limb }, 30);
            Assert.That(climber.Feedback.Loose(limb), Is.EqualTo(1f));
            Assert.That(climber.Feedback.Loose((Limb)(3 - (int)limb)), Is.Zero, "only the lifted one");

            var shown = new SkeletonPose();
            shown.CopyFrom(climber.Sim.Pose);
            FeedbackMotion.Loosen(shown, climber.Feedback);
            int i = (int)limb;
            Assert.That(hold.y - shown.Tip[i].y, Is.GreaterThan(limb.IsHand() ? 0.1f : 0.03f), "clearly below its hold");
            Assert.That(shown.Tip[i].z, Is.GreaterThan(0.1f), "and off the wall");
            Assert.That(Vector3.Distance(shown.Middle[i], shown.End[i]), Is.EqualTo(Vector3.Distance(climber.Sim.Pose.Middle[i], climber.Sim.Pose.End[i])).Within(0.003f));

            Step(climber, new ClimberInput { Selected = limb, Move = Vector2.up }, 15);
            Assert.That(climber.Feedback.Loose(limb), Is.Zero, "a limb on its way is shown where it really is");
        }

        /// <summary>The colour alone was not noticed. Slower than any trembling, and it never looks rested in between.</summary>
        [Test]
        public void TiredForearmThrobsSlowly()
        {
            float least = 1f, most = 0f;
            for (float time = 0f; time < 2f; time += Dt)
            {
                least = Mathf.Min(least, FeedbackMotion.Throb(1f, time));
                most = Mathf.Max(most, FeedbackMotion.Throb(1f, time));
            }
            Assert.That(most, Is.GreaterThan(0.95f));
            Assert.That(least, Is.InRange(0.25f, 0.5f));
            Assert.That(FeedbackMotion.Throb(0f, 0.2f), Is.Zero);
            Assert.That(FeedbackMotion.ThrobsPerSecond, Is.LessThan(2f));
        }

        [Test]
        public void EvenTheWorstMistakeLeavesHalfASecond()
        {
            // Hands on edges turned upside down: nothing holds the body.
            ClimberSimulation sim = Create(Station(new HoldPlacement(HoldKind.Edge, -0.25f, 1.5f, 180f), new HoldPlacement(HoldKind.Edge, 0.25f, 1.5f, 180f), HoldKind.Smear),
                tuning: new ClimberTuning());
            float worst = 0f, lacking = 0f;
            while (sim.GraceUsed <= sim.Tuning.grace)
            {
                Assert.That(lacking, Is.LessThan(5f), "something holds the body");
                sim.Step(LiftRightHand, Dt);
                worst = Mathf.Max(worst, sim.Residual);
                if (sim.Residual > sim.Tuning.residualTolerance) lacking += Dt;
            }
            Assert.That(worst, Is.GreaterThan(3f * sim.Tuning.residualTolerance), "not the worst mistake");
            Assert.That(lacking, Is.GreaterThanOrEqualTo(0.5f));
        }

        /// <summary>The hand has worked alone for some seconds and is back in a safe place.</summary>
        [Test]
        public void TiredHandCanBeSafe()
        {
            var climber = Climber(HoldKind.Sloper, HoldKind.Foothold);
            Step(climber, LiftRightHand, 800);
            Step(climber, default, 200);
            Assert.That(climber.Sim.State(Limb.RightHand), Is.EqualTo(LimbState.Planted));
            Assert.That(climber.Feedback.Tired(Limb.LeftHand), Is.GreaterThan(Clear));
            Assert.That(climber.Feedback.Tired(Limb.RightHand), Is.LessThan(0.05f), "only the hand that worked");
            Assert.That(Strongest(climber.Feedback), Is.Zero);
            Assert.That(climber.Feedback.Losing, Is.Zero);
        }

        [Test]
        public void HandAtItsLimitDoesNotHaveToBeTired()
        {
            var climber = Climber(HoldKind.Edge, HoldKind.Smear);
            Step(climber, LiftRightHand, 40);
            Assert.That(climber.Feedback.Tremble(Limb.LeftHand), Is.GreaterThan(0.8f));
            Assert.That(climber.Feedback.Tired(Limb.LeftHand), Is.LessThan(0.05f));
        }

        /// <summary>A limb that has worked a little shows nothing, and later the signal only grows.</summary>
        [Test]
        public void TirednessHasANeutralZoneAndThenGrowsWithoutDelay()
        {
            var climber = Climber(HoldKind.Sloper, HoldKind.Foothold);
            float last = 0f;
            int neutral = 0, shown = 0;
            for (int i = 0; i < 1500; i++)
            {
                Step(climber, LiftRightHand);
                float energy = climber.Sim.Energy(Limb.LeftHand), tired = climber.Feedback.Tired(Limb.LeftHand);
                Assert.That(tired, Is.GreaterThanOrEqualTo(last), $"step {i}");
                last = tired;
                if (energy >= 0.85f)
                {
                    Assert.That(tired, Is.Zero, $"energy {energy:F2}");
                    if (energy < 0.99f) neutral++;
                }
                else shown++;
                // Falls start at about this energy, so the player has to see it by now.
                if (energy < 0.7f) Assert.That(tired, Is.GreaterThan(Clear), $"energy {energy:F2}");
                if (energy < 0.6f) Assert.That(tired, Is.GreaterThan(0.8f), $"energy {energy:F2}");
            }
            Assert.That(neutral, Is.GreaterThan(50));
            Assert.That(shown, Is.GreaterThan(300));
            Assert.That(last, Is.GreaterThan(0.95f));
        }

        /// <summary>The climber holds on again: nothing shakes or trembles from this step on. Only the colour says that little grace is left.</summary>
        [Test]
        public void RescueStopsTheShakingAtOnce()
        {
            // On edges the body would sink too low to reach its own hold again.
            var climber = Climber(HoldKind.SloperEasy, HoldKind.Smear);
            int i = 0;
            for (; climber.Feedback.Losing < 0.5f; i++)
            {
                Assert.That(i, Is.LessThan(500), "the body never lacks balance");
                Step(climber, LiftRightHand);
            }
            Assert.That(climber.Feedback.Shaking, Is.EqualTo(climber.Feedback.Losing));
            int rescued = -1;
            for (i = 0; i < 300; i++)
            {
                Step(climber, default);
                if (rescued < 0 && climber.Sim.Residual <= climber.Sim.Tuning.residualTolerance) rescued = i;
                if (climber.Sim.Residual <= climber.Sim.Tuning.residualTolerance) Assert.That(climber.Feedback.Shaking, Is.Zero, $"step {i}");
                for (Limb limb = Limb.LeftHand; limb <= Limb.RightFoot; limb++)
                    if (climber.Sim.Use(limb) <= ClimberFeedback.TrembleFrom) Assert.That(climber.Feedback.Tremble(limb), Is.Zero, $"{limb} in step {i}");
                if (i == rescued) Assert.That(climber.Feedback.Losing, Is.GreaterThan(0.4f), "the grace comes back slowly");
            }
            Assert.That(rescued, Is.InRange(0, 100));
            Assert.That(Strongest(climber.Feedback), Is.Zero);
            Assert.That(climber.Feedback.Losing, Is.LessThan(0.3f));
        }

        static void AssertBonesKeepTheirLength(SkeletonPose shown, SkeletonPose still, float tolerance, string when)
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.That(Vector3.Distance(shown.Root[i], shown.Middle[i]), Is.EqualTo(Vector3.Distance(still.Root[i], still.Middle[i])).Within(tolerance), $"{(Limb)i} {when}");
                Assert.That(Vector3.Distance(shown.Middle[i], shown.End[i]), Is.EqualTo(Vector3.Distance(still.Middle[i], still.End[i])).Within(tolerance), $"{(Limb)i} {when}");
            }
        }

        [Test]
        public void ShoulderOfATiredArmSinksAndItsHandStays()
        {
            var climber = Climber(HoldKind.Sloper, HoldKind.Foothold);
            Step(climber, LiftRightHand, 1400);
            Step(climber, default, 200);
            Assert.That(climber.Feedback.Tired(Limb.LeftHand), Is.GreaterThan(0.6f));
            SkeletonPose still = climber.Sim.Pose;
            var shown = new SkeletonPose();
            shown.CopyFrom(still);
            FeedbackMotion.Tire(shown, climber.Feedback);
            Assert.That(shown.Root[0].y - still.Root[0].y, Is.InRange(-FeedbackMotion.ShoulderDrop - 1e-3f, -0.02f));
            Assert.That(Vector3.Distance(shown.Root[1], still.Root[1]), Is.LessThan(0.005f), "the other arm is rested");
            Assert.That(Angle(shown), Is.GreaterThan(Angle(still) + 3f), "the arm gets straighter");
            for (int i = 0; i < 4; i++)
            {
                Assert.That(shown.Tip[i], Is.EqualTo(still.Tip[i]), $"{(Limb)i}");
                Assert.That(shown.End[i], Is.EqualTo(still.End[i]), $"{(Limb)i}");
            }
            Assert.That(shown.Hips, Is.EqualTo(still.Hips));
            AssertBonesKeepTheirLength(shown, still, 1e-3f, "at rest");

            static float Angle(SkeletonPose pose) => Vector3.Angle(pose.Root[0] - pose.Middle[0], pose.End[0] - pose.Middle[0]);
        }

        /// <summary>An arm that hangs straight has nothing left to straighten. The picture must not pull it longer.</summary>
        [Test]
        public void StraightArmIsNeverPulledLonger()
        {
            var pose = new SkeletonPose();
            for (float high = 1.9f; high < 2.2f; high += 0.01f)
            {
                var tips = new[] { new Vector3(-0.19f, high, 0f), new Vector3(0.19f, high, 0f), new Vector3(-0.2f, 0.1f, 0f), new Vector3(0.2f, 0.1f, 0f) };
                pose.Build(new Vector3(0f, 1f, 0.35f), Quaternion.identity, Quaternion.identity, tips);
                float before = Vector3.Distance(pose.Root[0], pose.End[0]);
                pose.SinkShoulder(Limb.LeftHand, FeedbackMotion.ShoulderDrop, false);
                float longest = Mathf.Max(before, (BodyModel.UpperArm + BodyModel.Forearm) * BodyModel.Straight);
                Assert.That(Vector3.Distance(pose.Root[0], pose.End[0]), Is.LessThan(longest + 1e-3f), $"hand at {high:F2} m");
            }
        }

        /// <summary>The strongest signal: the whole body moves, clearly more than one trembling elbow, but hands and feet stay on their holds.</summary>
        [Test]
        public void BodyThatIsAboutToFallShakesAsAWhole()
        {
            var climber = Climber(HoldKind.Edge, HoldKind.Smear);
            while (climber.Sim.GraceUsed <= climber.Sim.Tuning.grace) Step(climber, LiftRightHand);
            SkeletonPose still = climber.Sim.Pose;
            var shown = new SkeletonPose();
            float hips = 0f, head = 0f;
            for (float time = 0f; time < 5f; time += 0.013f)
            {
                shown.CopyFrom(still);
                FeedbackMotion.Shake(shown, climber.Feedback, time);
                hips = Mathf.Max(hips, Vector3.Distance(shown.Hips, still.Hips));
                head = Mathf.Max(head, Vector3.Distance(shown.HeadTop, still.HeadTop));
                for (int i = 0; i < 4; i++)
                    if (climber.Sim.State((Limb)i) == LimbState.Planted) Assert.That(shown.Tip[i], Is.EqualTo(still.Tip[i]), $"{(Limb)i}");
            }
            // The elbow trembles by 6 mm at most.
            Assert.That(hips, Is.InRange(0.01f, 0.025f));
            Assert.That(head, Is.InRange(0.01f, 0.025f));
        }
    }
}
