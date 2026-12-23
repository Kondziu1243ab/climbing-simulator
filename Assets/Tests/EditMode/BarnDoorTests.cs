using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>P10: the left side holds on, the right side has nothing. Also limbs without a hold and the turn of the body.</summary>
    public class BarnDoorTests
    {
        const float Dt = 0.01f;

        static ClimberSimulation Create(float hipAssist)
        {
            BoardLayout board = BoardLayouts.Get("P10");
            return new ClimberSimulation(board.Data(), board.Start, board.Up, new ClimberTuning { hipAssist = hipAssist });
        }

        static void Hold(ClimberSimulation sim, float stick, float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Dt); i > 0; i--) sim.Step(new ClimberInput { Move = new Vector2(stick, 0f) }, Dt);
        }

        [Test]
        public void HipsInTheMiddleAreOutOfBalanceAsInPython()
        {
            ClimberSimulation sim = Create(0f);
            Assert.That(sim.Residual, Is.EqualTo(0.11f).Within(0.02f));
            Hold(sim, 0f, 2f);
            Assert.That(sim.Residual, Is.GreaterThan(sim.Tuning.residualTolerance), "without the helper nobody saves the balance");
        }

        [Test]
        public void PlayerClosesTheDoorWithTheHipStick()
        {
            ClimberSimulation sim = Create(0f);
            Hold(sim, -1f, 1f);
            Assert.That(sim.Residual, Is.LessThan(0.5f * sim.Tuning.residualTolerance));
            Assert.That(Mathf.Abs(sim.Turn), Is.LessThan(3f));
        }

        /// <summary>The answer to the question of this board: with the helper the player has nothing left to do.</summary>
        [Test]
        public void HelperClosesTheDoorAlone()
        {
            ClimberSimulation sim = Create(1f);
            Hold(sim, 0f, 1.5f);
            Assert.That(sim.Residual, Is.LessThan(0.02f));
        }

        [Test]
        public void HipsTooFarRightOpenTheDoor()
        {
            ClimberSimulation sim = Create(0f);
            Hold(sim, 1f, 1.2f);
            Assert.That(sim.Turn, Is.LessThan(-25f));
            Assert.That(sim.Pose.Root[1].z - sim.Pose.Root[0].z, Is.GreaterThan(0.12f), "the right shoulder must leave the wall");
            Assert.That(sim.Pose.Root[3].z - sim.Pose.Root[2].z, Is.GreaterThan(0.05f), "the hips must turn with the shoulders");
        }

        /// <summary>The helper leans to the left, so the full stick brings the hips only to the middle: the door opens a little.</summary>
        [Test]
        public void HelperKeepsTheDoorAlmostClosed()
        {
            ClimberSimulation sim = Create(1f);
            float widest = 0f;
            for (int i = 0; i < 120; i++)
            {
                Hold(sim, 1f, Dt);
                widest = Mathf.Min(widest, sim.Turn);
            }
            Assert.That(widest, Is.InRange(-30f, -5f));
            Hold(sim, 0f, 2.5f);
            Assert.That(Mathf.Abs(sim.Turn), Is.LessThan(3f), "the door must close again");
        }

        [Test]
        public void FreeLimbHangsStillAndCarriesNothing()
        {
            ClimberSimulation sim = Create(1f);
            Hold(sim, 0f, 6f);
            Vector3 before = sim.Pose.Tip[1];
            Hold(sim, 0f, 1f);
            Assert.That(Vector3.Distance(before, sim.Pose.Tip[1]), Is.LessThan(0.01f));
            foreach (Limb limb in new[] { Limb.RightHand, Limb.RightFoot })
            {
                Assert.That(sim.State(limb), Is.EqualTo(LimbState.Free));
                Assert.That(sim.Force(limb), Is.EqualTo(Vector3.zero));
                Vector3 hang = sim.Pose.Tip[(int)limb] - sim.Pose.Root[(int)limb];
                Assert.That(Vector3.Angle(hang, -sim.Up), Is.LessThan(12f), $"{limb} must hang straight down");
            }
        }

        [Test]
        public void FreeHandWithoutACandidateHangsAgain()
        {
            ClimberSimulation sim = Create(1f);
            for (int i = 0; i < 30; i++) sim.Step(new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up }, Dt);
            Assert.That(sim.State(Limb.RightHand), Is.EqualTo(LimbState.Moving));
            sim.Step(default, Dt);
            Assert.That(sim.State(Limb.RightHand), Is.EqualTo(LimbState.Free));
            Assert.That(sim.HoldOf(Limb.RightHand), Is.EqualTo(-1));
        }

        [Test]
        public void LastGripCannotBeLetGo()
        {
            ClimberSimulation sim = Create(1f);
            for (int i = 0; i < 200; i++)
            {
                sim.Step(new ClimberInput { Selected = i / 3 % 2 == 0 ? Limb.LeftHand : Limb.LeftFoot, Move = Vector2.left }, Dt);
                int planted = 0;
                for (int limb = 0; limb < 4; limb++) if (sim.State((Limb)limb) == LimbState.Planted) planted++;
                Assert.That(planted, Is.GreaterThan(0), $"step {i}");
            }
        }

        /// <summary>A far reach brings the shoulder and the hip of that side to the wall, on both sides alike.</summary>
        [TestCase(Limb.RightHand), TestCase(Limb.LeftHand)]
        public void FarReachTurnsHipsAndShouldersTowardsTheWall(Limb hand)
        {
            List<HoldData> holds = BoardLayouts.Get("P9").Data();
            var sim = new ClimberSimulation(holds, new[] { 0, 1, 2, 3 }, Vector3.up, new ClimberTuning());
            for (int i = 0; i < 100; i++) sim.Step(default, Dt);
            int near = (int)hand;
            for (int i = 0; i < 100; i++) sim.Step(new ClimberInput { Selected = hand, Move = new Vector2(hand.Side(), 0.3f) }, Dt);
            Assert.That(sim.Pose.Root[1 - near].z - sim.Pose.Root[near].z, Is.GreaterThan(0.02f), "shoulders");
            Assert.That(sim.Pose.Root[3 - near].z - sim.Pose.Root[2 + near].z, Is.GreaterThan(0.01f), "hips");
        }
    }
}
