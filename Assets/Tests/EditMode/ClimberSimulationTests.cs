using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    public class ClimberSimulationTests
    {
        const float Dt = 0.01f;

        static ClimberSimulation Create(List<HoldData> holds, ClimberTuning tuning = null, float overhang = 0f) =>
            new ClimberSimulation(holds, BoardLayouts.Start, Quaternion.Euler(-overhang, 0f, 0f) * Vector3.up, tuning ?? new ClimberTuning());

        static readonly Limb[] LadderOrder = { Limb.RightFoot, Limb.RightHand, Limb.LeftFoot, Limb.LeftHand };

        /// <summary>Plays like a person: hold the button, steer to the hold, let go, wait a moment.</summary>
        static bool MoveTo(ClimberSimulation sim, List<HoldData> holds, Limb limb, int target, Action check = null, float limit = 3f)
        {
            for (float t = 0; t < limit; t += Dt)
            {
                Vector2 offset = holds[target].Position - sim.Aim;
                Vector2 move = t == 0 ? Vector2.zero : Vector2.ClampMagnitude(offset * 12f, 1f);
                sim.Step(new ClimberInput { Selected = limb, Move = move }, Dt);
                check?.Invoke();
                if (t > 0 && sim.Candidate == target) break;
            }
            Wait(sim, 0.5f, check);
            return sim.HoldOf(limb) == target && sim.State(limb) == LimbState.Planted;
        }

        static void Wait(ClimberSimulation sim, float seconds, Action check = null)
        {
            for (float t = 0; t < seconds; t += Dt)
            {
                sim.Step(default, Dt);
                check?.Invoke();
            }
        }

        static void AssertBodyIsIntact(ClimberSimulation sim, List<HoldData> holds)
        {
            SkeletonPose pose = sim.Pose;
            Assert.That(float.IsNaN(sim.Hips.sqrMagnitude), Is.False);
            Assert.That(sim.Hips.z, Is.InRange(BodyModel.MinWallDistance - 0.01f, BodyModel.MaxWallDistance + 0.01f));
            for (int i = 0; i < 4; i++)
            {
                bool hand = i < 2;
                Assert.That(Vector3.Distance(pose.Root[i], pose.Middle[i]), Is.EqualTo(hand ? 0.28f : 0.42f).Within(0.003f), "upper bone");
                Assert.That(Vector3.Distance(pose.Middle[i], pose.End[i]), Is.EqualTo(hand ? 0.27f : 0.43f).Within(0.003f), "lower bone");
                Assert.That(Vector3.Distance(pose.End[i], pose.Tip[i]), Is.EqualTo(hand ? 0.10f : 0.09f).Within(0.003f), "hand or foot");
                if (sim.State((Limb)i) == LimbState.Planted)
                    Assert.That(Vector3.Distance(pose.Tip[i], holds[sim.HoldOf((Limb)i)].Position), Is.LessThan(0.001f), "grip slipped");
            }
        }

        [Test]
        public void P1_CanBeClimbedToTheTop()
        {
            const int rows = 5;
            var holds = BoardLayouts.P1(rows);
            var sim = Create(holds);
            void Check() => AssertBodyIsIntact(sim, holds);
            for (int k = 1; k <= rows; k++)
                foreach (Limb limb in LadderOrder)
                {
                    Assert.That(MoveTo(sim, holds, limb, 4 * k + (int)limb, Check), Is.True, $"row {k}, {limb}");
                    Assert.That(Mathf.Abs(sim.Hips.x), Is.LessThan(0.2f), "hips must stay between the holds");
                }
            Assert.That(sim.Residual, Is.LessThan(sim.Tuning.residualTolerance));
        }

        [Test]
        public void P9_FarHoldNeedsHigherFeet()
        {
            var holds = BoardLayouts.P9();
            var low = Create(holds);
            Assert.That(MoveTo(low, holds, Limb.RightHand, 6), Is.False, "reached with low feet");
            Assert.That(low.HoldOf(Limb.RightHand), Is.EqualTo(1), "hand should return to its hold");
            Assert.That(low.State(Limb.RightHand), Is.EqualTo(LimbState.Planted));

            var high = Create(holds);
            Assert.That(MoveTo(high, holds, Limb.RightFoot, 5), Is.True);
            Assert.That(MoveTo(high, holds, Limb.LeftFoot, 4), Is.True);
            Assert.That(MoveTo(high, holds, Limb.RightHand, 6, () => AssertBodyIsIntact(high, holds)), Is.True, "did not reach with high feet");
        }

        [Test]
        public void ReleasedLimbWithoutHoldReturns()
        {
            var holds = BoardLayouts.P1();
            var sim = Create(holds);
            for (int i = 0; i < 20; i++) sim.Step(new ClimberInput { Selected = Limb.LeftHand, Move = Vector2.left }, Dt);
            Assert.That(sim.State(Limb.LeftHand), Is.EqualTo(LimbState.Moving));
            Wait(sim, 1f);
            Assert.That(sim.State(Limb.LeftHand), Is.EqualTo(LimbState.Planted));
            Assert.That(sim.HoldOf(Limb.LeftHand), Is.EqualTo(0));
        }

        [Test]
        public void SelectedHandReactsImmediately()
        {
            var sim = Create(BoardLayouts.P1());
            var input = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.right };
            Vector3 before = sim.Pose.Tip[1];
            for (int i = 0; i < 5; i++) sim.Step(input, Dt);
            Assert.That(sim.Pose.Tip[1].x - before.x, Is.GreaterThan(0.04f));
        }

        [Test]
        public void LiftingAFootDropsTheBodyAndItRecovers()
        {
            var sim = Create(BoardLayouts.P1());
            Wait(sim, 1f);
            float start = sim.Hips.y, lowest = start;
            var input = new ClimberInput { Selected = Limb.RightFoot };
            for (int i = 0; i < 200; i++)
            {
                sim.Step(input, Dt);
                lowest = Mathf.Min(lowest, sim.Hips.y);
            }
            Assert.That(start - lowest, Is.InRange(0.01f, 0.15f), "weight must be visible");
            Assert.That(sim.Velocity.magnitude, Is.LessThan(0.05f), "body must settle");
        }

        [Test]
        public void HipStickMovesHipsOnlyWhenEnabled()
        {
            foreach (bool enabled in new[] { true, false })
            {
                var sim = Create(BoardLayouts.P1(), new ClimberTuning { hipStick = enabled });
                Wait(sim, 1f);
                float start = sim.Hips.x;
                for (int i = 0; i < 100; i++) sim.Step(new ClimberInput { Move = Vector2.right }, Dt);
                Assert.That(sim.Hips.x - start, enabled ? Is.GreaterThan(0.08f) : Is.LessThan(0.02f));
            }
        }

        [Test]
        public void RestingBodyIsStill()
        {
            var sim = Create(BoardLayouts.P1());
            Wait(sim, 2f);
            Vector3 min = sim.Hips, max = sim.Hips;
            Wait(sim, 2f, () => { min = Vector3.Min(min, sim.Hips); max = Vector3.Max(max, sim.Hips); });
            Assert.That((max - min).magnitude, Is.LessThan(0.01f));
        }

        /// <summary>The test against floating: forces on the holds must explain every acceleration of the body.</summary>
        [Test]
        public void HoldsCarryEveryMovementOfTheBody()
        {
            var holds = BoardLayouts.P1();
            var sim = Create(holds);
            Wait(sim, 1f);
            Vector3 velocity = sim.Velocity;
            float unexplained = 0f, moved = 0f, peakUse = 0f, restUse = 0f;
            int steps = 0;
            for (int i = 0; i < 4; i++) restUse = Mathf.Max(restUse, sim.Use((Limb)i));
            void Check()
            {
                Vector3 acceleration = (sim.Velocity - velocity) / Dt / 9.81f, forces = Vector3.zero;
                velocity = sim.Velocity;
                for (int i = 0; i < 4; i++)
                {
                    forces += sim.Force((Limb)i);
                    peakUse = Mathf.Max(peakUse, sim.Use((Limb)i));
                }
                unexplained += (acceleration + sim.Up - forces).sqrMagnitude;
                moved += acceleration.sqrMagnitude;
                steps++;
            }
            for (int k = 1; k <= 5; k++)
                foreach (Limb limb in LadderOrder) MoveTo(sim, holds, limb, 4 * k + (int)limb, Check);
            Assert.That(Mathf.Sqrt(moved / steps), Is.GreaterThan(0.05f), "the body must really move");
            Assert.That(Mathf.Sqrt(unexplained / steps), Is.LessThan(0.05f), "body weights that come from nowhere");
            Assert.That(peakUse, Is.GreaterThan(1.3f * restUse), "moving must cost more than standing");
        }

        /// <summary>As in Cairn: the limb goes first, the body follows only when the arm is not long enough.</summary>
        [Test]
        public void HandMovesFirstAndHipsFollowWhenItIsTooFar()
        {
            var sim = Create(BoardLayouts.P1());
            Wait(sim, 1f);
            Vector3 hips = sim.Hips, hand = sim.Pose.Tip[1];
            var input = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up };
            for (int i = 0; i < 20; i++) sim.Step(input, Dt);
            Assert.That((sim.Pose.Tip[1] - hand).magnitude, Is.GreaterThan(0.2f));
            Assert.That((sim.Hips - hips).magnitude, Is.LessThan(0.03f), "hips moved too early");
            for (int i = 0; i < 100; i++) sim.Step(input, Dt);
            Assert.That(sim.Hips.y - hips.y, Is.GreaterThan(0.15f), "hips did not follow");
        }

        [Test]
        public void StretchedHandGrabsTheHoldNextToItEvenWhenTheAimRunsAhead()
        {
            var holds = BoardLayouts.P1();
            var sim = Create(holds);
            Wait(sim, 1f);
            int next = -1;
            for (int i = 0; i < 150 && next < 0; i++)
            {
                sim.Step(new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up }, Dt);
                Vector2 hand = sim.Pose.Tip[1];
                if (((Vector2)sim.Aim - hand).magnitude > 1.5f * sim.Tuning.magnetRadius)
                    next = holds.FindIndex(4, h => h.ForHands && Vector2.Distance(h.Position, hand) < 0.05f);
            }
            Assert.That(next, Is.GreaterThan(0), "the hand should pass next to a hold with the aim ahead");
            Wait(sim, 0.5f);
            Assert.That(sim.HoldOf(Limb.RightHand), Is.EqualTo(next));
        }

        [Test]
        public void JointsStayWithinTheirLimits()
        {
            var holds = BoardLayouts.P1();
            var sim = Create(holds);
            void Check()
            {
                for (int i = 0; i < 4; i++)
                {
                    float angle = Vector3.Angle(sim.Pose.Root[i] - sim.Pose.Middle[i], sim.Pose.End[i] - sim.Pose.Middle[i]);
                    Assert.That(angle, Is.GreaterThan((i < 2 ? BodyModel.MinElbowAngle : BodyModel.MinKneeAngle) - 1f), $"{(Limb)i} bends too far");
                    Assert.That(sim.Pose.Middle[i].z, Is.GreaterThan(BodyModel.JointClearance - 0.01f), $"{(Limb)i} is inside the wall");
                }
            }
            for (int k = 1; k <= 5; k++)
                foreach (Limb limb in LadderOrder) MoveTo(sim, holds, limb, 4 * k + (int)limb, Check);
        }

        [Test]
        public void OverhangCanBeClimbedAndHeldStill()
        {
            var holds = BoardLayouts.P1(2);
            var sim = Create(holds, null, 30f);
            Assert.That(sim.Up.z, Is.EqualTo(-0.5f).Within(0.001f), "gravity must pull away from the wall");
            for (int k = 1; k <= 2; k++)
                foreach (Limb limb in LadderOrder)
                    Assert.That(MoveTo(sim, holds, limb, 4 * k + (int)limb), Is.True, $"row {k}, {limb}");
            var lifted = new ClimberInput { Selected = Limb.RightFoot };
            for (int i = 0; i < 200; i++) sim.Step(lifted, Dt);
            Vector3 hips = sim.Hips;
            for (int i = 0; i < 100; i++)
            {
                sim.Step(lifted, Dt);
                Assert.That((sim.Hips - hips).magnitude, Is.LessThan(0.02f), "body must not shake on three good holds");
            }
        }

        [Test]
        public void RandomInputNeverBreaksTheBody()
        {
            var holds = BoardLayouts.P1();
            for (int seed = 0; seed < 5; seed++)
            {
                var random = new System.Random(seed);
                var sim = Create(holds);
                var input = new ClimberInput();
                for (int i = 0; i < 600; i++)
                {
                    if (random.NextDouble() < 0.05)
                    {
                        int limb = random.Next(6);
                        input.Selected = limb < 4 ? (Limb?)limb : null;
                    }
                    if (random.NextDouble() < 0.05)
                        input.Move = Quaternion.Euler(0f, 0f, random.Next(360)) * Vector2.up;
                    sim.Step(input, Dt);
                    AssertBodyIsIntact(sim, holds);
                }
                Wait(sim, 2f);
                for (int i = 0; i < 4; i++)
                    Assert.That(sim.State((Limb)i), Is.EqualTo(LimbState.Planted), $"seed {seed}: {(Limb)i} is stuck");
            }
        }
    }
}
