using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Signals for the player (plan 2.7): the right one, at once, and without touching the climbing.</summary>
    [Category(Group.Body)]
    public class FeedbackTests
    {
        sealed class Player
        {
            public readonly ClimberSimulation Simulation;
            public readonly ClimberFeedback Feedback = new ClimberFeedback();

            public Player(string name, float helper = 1f) : this(BoardLayouts.Get(name), helper) { }

            public Player(BoardLayout board, float helper = 1f)
            {
                Simulation = Create(board, new ClimberTuning { fatigue = false, canFall = false, hipAssist = helper });
            }

            public Player(ClimberSimulation simulation) => Simulation = simulation;

            public Player Step(ClimberInput input, int steps = 1)
            {
                for (int i = 0; i < steps; i++)
                {
                    Simulation.Step(input, Dt);
                    Feedback.Step(Simulation, Dt);
                }
                return this;
            }
        }

        [Test]
        public void CalmClimberShowsNothing()
        {
            var climber = new Player("P1").Step(default, 100);
            for (int i = 0; i < 200; i++)
            {
                climber.Step(default);
                for (Limb limb = Limb.LeftHand; limb <= Limb.RightFoot; limb++) Assert.That(climber.Feedback.Tremble(limb), Is.Zero, limb.ToString());
                Assert.That(climber.Feedback.Sway, Is.Zero);
                Assert.That(climber.Feedback.Opening, Is.LessThan(0.01f));
            }
        }

        [Test]
        public void TremblingComesInTheStepInWhichTheLoadCrossesTheLimit()
        {
            var climber = new Player("P3").Step(default, 200);
            int crossed = -1;
            for (int i = 0; i < 200; i++)
            {
                climber.Step(i < 100 ? LiftRightHand : default);
                float use = climber.Simulation.Use(Limb.LeftHand);
                if (crossed < 0 && use > ClimberFeedback.TrembleFrom) crossed = i;
                // The whole signal, not only its beginning: a signal that rises or fades slowly is late as well.
                float due = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClimberFeedback.TrembleFrom, ClimberFeedback.TrembleTo, use));
                Assert.That(climber.Feedback.Tremble(Limb.LeftHand), Is.EqualTo(due).Within(1e-4f), $"step {i}");
            }
            Assert.That(crossed, Is.GreaterThanOrEqualTo(0), "the hand never got tired of the load");
        }

        /// <summary>The same hand in the air, only the feet differ (moved here from plan 2.4).</summary>
        [Test]
        public void HoldingHandTremblesOnSmearsButNotOnFootholds()
        {
            ClimberFeedback smears = new Player("P3").Step(default, 200).Step(LiftRightHand, 150).Feedback;
            ClimberFeedback footholds = new Player("P1").Step(default, 200).Step(LiftRightHand, 150).Feedback;
            Assert.That(smears.Tremble(Limb.LeftHand), Is.GreaterThan(0.8f));
            Assert.That(footholds.Tremble(Limb.LeftHand), Is.Zero);
            // The picture also shows the reason: the feet cannot help.
            Assert.That(Mathf.Max(smears.Slip(Limb.LeftFoot), smears.Slip(Limb.RightFoot)), Is.GreaterThan(0.8f));
            Assert.That(smears.Slip(Limb.LeftHand), Is.LessThan(0.2f), "the hand only suffers");
            Assert.That(Mathf.Max(footholds.Slip(Limb.LeftFoot), footholds.Slip(Limb.RightFoot)), Is.Zero);
        }

        [Test]
        public void FeetOnSmearsDoNotSlipUnderCalmHands()
        {
            var climber = new Player("P3").Step(default, 200);
            Assert.That(climber.Simulation.Slip(Limb.LeftFoot), Is.GreaterThan(0.95f), "at the edge of friction");
            Assert.That(climber.Feedback.Slip(Limb.LeftFoot), Is.Zero);
        }

        /// <summary>One trouble, one reason: the hand hangs on an edge turned away, so the feet are not to blame (puzzle 6).</summary>
        [Test]
        public void BadAngleDoesNotBlameTheFeet()
        {
            var holds = new[]
            {
                new HoldPlacement(HoldKind.Edge, -0.25f, 1.5f, 180f), new HoldPlacement(HoldKind.Jug, 0.25f, 1.5f),
                new HoldPlacement(HoldKind.Foothold, -0.2f, 0.1f), new HoldPlacement(HoldKind.Foothold, 0.2f, 0.1f)
            };
            var climber = new Player(new BoardLayout("test", "", 10f, holds, new ClimbMove[0])).Step(default, 200).Step(LiftRightHand, 40);
            // Right after the right hand let go. A moment later the body stands up to where even this hold is good enough.
            Assert.That(climber.Feedback.Tremble(Limb.LeftHand), Is.GreaterThan(0.8f));
            Assert.That(climber.Simulation.Quality(Limb.LeftHand), Is.LessThan(0.75f));
            Assert.That(climber.Simulation.Slip(Limb.RightFoot), Is.GreaterThan(0.95f), "the foot is at the edge as well");
            Assert.That(climber.Feedback.Slip(Limb.RightFoot), Is.LessThan(0.05f));
            Assert.That(climber.Feedback.Slip(Limb.LeftHand), Is.GreaterThan(0.8f), "the hand itself is the reason");
        }

        [Test]
        public void SlippingFootGoesDownFromItsHoldAndMovesNothingElse()
        {
            var climber = new Player("P3").Step(default, 200).Step(LiftRightHand, 150);
            Limb foot = climber.Feedback.Slip(Limb.LeftFoot) > 0.5f ? Limb.LeftFoot : Limb.RightFoot;
            var shown = new SkeletonPose();
            float furthest = 0f, nearest = 1f, lowest = 0f;
            for (int i = 0; i < 200; i++)
            {
                climber.Step(LiftRightHand);
                SkeletonPose still = climber.Simulation.Pose;
                shown.CopyFrom(still);
                FeedbackMotion.Slip(shown, climber.Feedback);
                Assert.That(shown.Tip[0], Is.EqualTo(still.Tip[0]), "the hand only suffers");
                Assert.That(shown.Hips, Is.EqualTo(still.Hips));
                Vector3 slide = shown.Tip[(int)foot] - still.Tip[(int)foot];
                furthest = Mathf.Max(furthest, slide.magnitude);
                nearest = Mathf.Min(nearest, slide.magnitude);
                lowest = Mathf.Min(lowest, slide.y);
            }
            Assert.That(furthest, Is.InRange(0.06f, FeedbackMotion.FootSlide + 1e-3f));
            Assert.That(nearest, Is.LessThan(0.01f), "it comes back to the hold");
            Assert.That(lowest, Is.LessThan(-0.03f), "the load pushes it down, and to the side as well");
        }

        /// <summary>The owner saw the right arm tremble while only the left side was holding (puzzle 3).</summary>
        [Test]
        public void LimbThatHangsGoesWithTheSwayingBody()
        {
            var climber = new Player("P10").Step(default, 200).Step(new ClimberInput { Move = Vector2.right }, 150);
            SkeletonPose still = climber.Simulation.Pose;
            var shown = new SkeletonPose();
            Assert.That(climber.Feedback.Sway, Is.GreaterThan(0.5f));
            int hanging = 0;
            for (int i = 0; i < 4; i++)
            {
                if (climber.Simulation.State((Limb)i) != LimbState.Free) continue;
                hanging++;
                for (float time = 0f; time < 2f; time += 0.05f)
                {
                    shown.CopyFrom(still);
                    FeedbackMotion.Sway(shown, climber.Feedback, time);
                    Vector3 shift = shown.Root[i] - still.Root[i];
                    Assert.That(Vector3.Distance(shown.Middle[i] - still.Middle[i], shift), Is.LessThan(1e-4f), $"joint of {(Limb)i}");
                    Assert.That(Vector3.Distance(shown.Tip[i] - still.Tip[i], shift), Is.LessThan(1e-4f), $"tip of {(Limb)i}");
                }
            }
            Assert.That(hanging, Is.EqualTo(2));
        }

        /// <summary>Nothing pulls a hanging arm, so its elbow must not bend and straighten while the body swings.</summary>
        [Test]
        public void HangingLimbSwingsWithoutChangingItsLength()
        {
            var climber = new Player("P10").Step(default, 200);
            for (int step = 0; step < 300; step++)
            {
                climber.Step(new ClimberInput { Move = Vector2.right });
                SkeletonPose pose = climber.Simulation.Pose;
                for (int i = 0; i < 4; i++)
                    if (climber.Simulation.State((Limb)i) == LimbState.Free)
                        Assert.That(Vector3.Distance(pose.Tip[i], pose.Root[i]) / BodyModel.Reach((Limb)i), Is.EqualTo(0.93f).Within(1e-3f), $"{(Limb)i} in step {step}");
            }
        }

        [Test]
        public void BodyWithoutReserveSwaysAndOpenDoorOpens()
        {
            Assert.That(new Player("P5p").Step(default, 200).Step(LiftRightHand, 150).Feedback.Sway, Is.GreaterThan(0.8f));
            var door = new Player("P10", helper: 0f).Step(new ClimberInput { Move = Vector2.left }, 200);
            Assert.That(door.Feedback.Opening, Is.LessThan(0.1f));
            door.Step(new ClimberInput { Move = Vector2.right }, 150);
            Assert.That(door.Feedback.Opening, Is.GreaterThan(0.5f));
        }

        [Test]
        public void FreshGripFlashesOnceAndOnlyOnItsLimb()
        {
            var climber = new Player("P1").Step(default, 100);
            climber.Step(LiftRightHand, 10);
            int grabs = climber.Simulation.GrabCount;
            while (climber.Simulation.GrabCount == grabs) climber.Step(default);
            Assert.That(climber.Feedback.Fresh(Limb.RightHand), Is.EqualTo(1f));
            Assert.That(climber.Feedback.Fresh(Limb.LeftHand), Is.Zero);
            climber.Step(default, Mathf.RoundToInt(ClimberFeedback.FreshSeconds / Dt));
            Assert.That(climber.Feedback.Fresh(Limb.RightHand), Is.LessThan(1e-3f));
        }

        [Test]
        public void PictureMovesJointsAndHipsButNeverHandsAndFeet()
        {
            var climber = new Player("P5p").Step(default, 200).Step(LiftRightHand, 150);
            Assert.That(climber.Feedback.Tremble(Limb.LeftHand), Is.GreaterThan(0.9f));
            SkeletonPose still = climber.Simulation.Pose;
            var shown = new SkeletonPose();
            float elbow = 0f, hips = 0f;
            for (float time = 0f; time < 5f; time += 0.013f)
            {
                shown.CopyFrom(still);
                FeedbackMotion.Sway(shown, climber.Feedback, time);
                FeedbackMotion.Tremble(shown, climber.Feedback, time);
                hips = Mathf.Max(hips, Vector3.Distance(shown.Hips, still.Hips));
                for (int i = 0; i < 4; i++)
                {
                    Assert.That(shown.Tip[i], Is.EqualTo(still.Tip[i]), $"tip of {(Limb)i}");
                    // Bones may stretch by a few centimetres at the worst moment, the capsules overlap more.
                    Assert.That(Vector3.Distance(shown.Root[i], shown.Middle[i]), Is.EqualTo(Vector3.Distance(still.Root[i], still.Middle[i])).Within(0.045f));
                    Assert.That(Vector3.Distance(shown.Middle[i], shown.End[i]), Is.EqualTo(Vector3.Distance(still.Middle[i], still.End[i])).Within(0.045f));
                }
                shown.CopyFrom(still);
                FeedbackMotion.Tremble(shown, climber.Feedback, time);
                elbow = Mathf.Max(elbow, Mathf.Abs(shown.Middle[0].x - still.Middle[0].x));
                Assert.That(shown.Hips, Is.EqualTo(still.Hips), "trembling is not swaying");
            }
            Assert.That(elbow, Is.InRange(0.004f, 0.0061f), "real muscles tremble by 2-6 mm");
            Assert.That(hips, Is.InRange(0.02f, 0.05f));
        }

        /// <summary>The owner twice found the trembling too strong. Half way to the limit it must be only a hint.</summary>
        [Test]
        public void TremblingIsFaintUntilTheLimitIsNear()
        {
            var climber = new Player("P3").Step(default, 200);
            var shown = new SkeletonPose();
            int faint = 0;
            for (int i = 0; i < 300; i++)
            {
                climber.Step(i / 50 % 2 == 0 ? LiftRightHand : default);
                float use = climber.Simulation.Use(Limb.LeftHand);
                if (use > 0.75f) continue;
                if (use > ClimberFeedback.TrembleFrom) faint++;
                shown.CopyFrom(climber.Simulation.Pose);
                FeedbackMotion.Tremble(shown, climber.Feedback, i * 0.01f);
                Assert.That(Vector3.Distance(shown.Middle[0], climber.Simulation.Pose.Middle[0]), Is.LessThan(0.002f), $"use {use:F2}");
            }
            Assert.That(faint, Is.GreaterThan(5), "the load never went through the range in question");
        }

        /// <summary>The player has to see which limb did not hold, and the body stays red while it falls.</summary>
        [Test]
        public void LimbThatLetGoIsMarkedUntilTheBodyIsSafe()
        {
            foreach (bool saved in new[] { true, false })
            {
                var climber = new Player(Create(Station(HoldKind.Jug, 0.25f, 1.5f, HoldKind.Smear), tuning: new ClimberTuning { rope = false })).Step(default, 100);
                for (int i = 0; i < 2000 && climber.Simulation.Phase == ClimberPhase.Holding; i++)
                {
                    Assert.That(climber.Feedback.Slipped(Limb.LeftHand), Is.Zero);
                    climber.Step(LiftRightHand);
                }
                Assert.That(climber.Simulation.Phase, Is.EqualTo(ClimberPhase.Slipping));
                Assert.That(climber.Feedback.Slipped(Limb.LeftHand), Is.EqualTo(1f), "in the same step");
                Assert.That(climber.Feedback.Slipped(Limb.RightHand), Is.Zero, "the player lifted this one");
                Assert.That(climber.Feedback.Losing, Is.EqualTo(1f));

                climber.Step(saved ? default : LiftRightHand, 300);
                Assert.That(climber.Simulation.Phase, Is.EqualTo(saved ? ClimberPhase.Holding : ClimberPhase.Falling));
                Assert.That(climber.Feedback.Slipped(Limb.LeftHand), Is.EqualTo(saved ? 0f : 1f));
                Assert.That(climber.Feedback.Losing, saved ? Is.LessThan(1f) : (NUnit.Framework.Constraints.IResolveConstraint)Is.EqualTo(1f));
                Assert.That(climber.Feedback.Shaking, Is.Zero);
            }
        }

        /// <summary>A hand to blame creeps on its hold. A longer slide looked like letting go.</summary>
        [Test]
        public void HandToBlameStaysOnItsHold()
        {
            var climber = new Player("P5p").Step(default, 200);
            var shown = new SkeletonPose();
            float furthest = 0f;
            for (int i = 0; i < 300; i++)
            {
                climber.Step(LiftRightHand);
                shown.CopyFrom(climber.Simulation.Pose);
                FeedbackMotion.Slip(shown, climber.Feedback);
                furthest = Mathf.Max(furthest, Vector3.Distance(shown.Tip[0], climber.Simulation.Pose.Tip[0]));
            }
            Assert.That(furthest, Is.InRange(0.005f, 0.02f));
        }
    }
}
