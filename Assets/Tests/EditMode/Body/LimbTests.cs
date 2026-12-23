using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Choosing a limb, steering it and taking a hold.</summary>
    [Category(Group.Body)]
    public class LimbTests
    {
        [Test]
        public void ReleasedLimbWithoutHoldReturns()
        {
            var holds = BoardLayouts.Get("P1").Data();
            var sim = Create(holds);
            for (int i = 0; i < 20; i++) sim.Step(new ClimberInput { Selected = Limb.LeftHand, Move = Vector2.left }, Dt);
            Assert.That(sim.State(Limb.LeftHand), Is.EqualTo(LimbState.Moving));
            sim.Wait(1f);
            Assert.That(sim.State(Limb.LeftHand), Is.EqualTo(LimbState.Planted));
            Assert.That(sim.HoldOf(Limb.LeftHand), Is.EqualTo(0));
        }

        /// <summary>Today a hold has room for one limb (plan 4.4 is going to change it for jugs).</summary>
        [Test]
        public void TwoHandsNeverShareAHold()
        {
            var holds = BoardLayouts.Get("P1").Data().GetRange(0, 4);
            ClimberSimulation sim = Create(holds).Wait(1f);
            for (int i = 0; i < 100; i++)
            {
                Vector2 way = holds[1].Position - sim.Aim;
                sim.Step(new ClimberInput { Selected = Limb.LeftHand, Move = i == 0 ? Vector2.zero : Vector2.ClampMagnitude(way * 12f, 1f) }, Dt);
                Assert.That(sim.Candidate, Is.Not.EqualTo(1), "offered a hold of the other hand");
            }
            Assert.That(Vector2.Distance(sim.Aim, holds[1].Position), Is.LessThan(0.05f), "the hand must really aim at it");
            sim.Wait(1f);
            Assert.That(sim.HoldOf(Limb.LeftHand), Is.EqualTo(0));
        }

        [Test]
        public void SelectedHandReactsImmediately()
        {
            var sim = Create("P1");
            var input = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.right };
            Vector3 before = sim.Pose.Tip[1];
            for (int i = 0; i < 5; i++) sim.Step(input, Dt);
            Assert.That(sim.Pose.Tip[1].x - before.x, Is.GreaterThan(0.04f));
        }

        /// <summary>As in Cairn: the limb goes first, the body follows only when the arm is not long enough.</summary>
        [Test]
        public void HandMovesFirstAndHipsFollowWhenItIsTooFar()
        {
            ClimberSimulation sim = Create("P1").Wait(1f);
            Vector3 hips = sim.Hips, hand = sim.Pose.Tip[1];
            var input = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up };
            for (int i = 0; i < 20; i++) sim.Step(input, Dt);
            Assert.That((sim.Pose.Tip[1] - hand).magnitude, Is.GreaterThan(0.2f));
            Assert.That((sim.Hips - hips).magnitude, Is.LessThan(0.03f), "hips moved too early");
            for (int i = 0; i < 100; i++) sim.Step(input, Dt);
            // The climber already stands, so the hips have only the last centimetres left.
            Assert.That(sim.Hips.y - hips.y, Is.GreaterThan(0.05f), "hips did not follow");
            Assert.That(Vector3.Distance(sim.Pose.Tip[1], hips + BodyModel.Root(Limb.RightHand)), Is.GreaterThan(BodyModel.ArmReach + 0.03f));
        }

        [Test]
        public void StretchedHandGrabsTheHoldNextToItEvenWhenTheAimRunsAhead()
        {
            var up = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up };
            var holds = BoardLayouts.Get("P1").Data().GetRange(0, 4);
            // Where does a fully stretched hand with the aim ahead of it end? The hold goes right there.
            ClimberSimulation scout = Create(holds).Wait(1f);
            for (int i = 0; i < 100; i++) scout.Step(up, Dt);
            Vector2 stretched = scout.Pose.Tip[1];
            holds.Add(new HoldPlacement(HoldKind.Jug, stretched.x, stretched.y - 0.03f).ToData());

            ClimberSimulation sim = Create(holds).Wait(1f);
            for (int i = 0; i < 100; i++) sim.Step(up, Dt);
            Assert.That(Vector2.Distance(sim.Aim, holds[4].Position), Is.GreaterThan(1.5f * sim.Tuning.magnetRadius), "the aim must be ahead");
            sim.Wait(0.5f);
            Assert.That(sim.HoldOf(Limb.RightHand), Is.EqualTo(4));
        }

        [Test]
        public void BodyComesToTheHoldEvenWhenTheStickIsLetGoNearIt()
        {
            var holds = BoardLayouts.Get("P1").Data().GetRange(0, 4);
            ClimberSimulation scout = Create(holds).Wait(1f);
            Vector3 shoulder = scout.Pose.Root[1];
            float inWall = Mathf.Sqrt(BodyModel.ArmReach * BodyModel.ArmReach - shoulder.z * shoulder.z);
            holds.Add(new HoldPlacement(HoldKind.Jug, shoulder.x + inWall + 0.06f, shoulder.y).ToData());

            ClimberSimulation sim = Create(holds).Wait(1f);
            // A gentle player lets go of the stick as soon as the magnet has the hold, and keeps the button.
            for (int i = 0; i < 100 && sim.OutOfReach != 4; i++)
                sim.Step(new ClimberInput { Selected = Limb.RightHand, Move = ((Vector2)(holds[4].Position - sim.Pose.Tip[1])).normalized }, Dt);
            Assert.That(sim.OutOfReach, Is.EqualTo(4), "the hold must be too far at first");
            int offered = 0;
            for (int i = 0; i < 150; i++)
            {
                sim.Step(new ClimberInput { Selected = Limb.RightHand }, Dt);
                if (sim.Candidate == 4) offered++;
            }
            Assert.That(offered, Is.GreaterThan(90), "the body must come to the hold and stay there");
        }

        [Test]
        public void P9_FarHoldNeedsHigherFeet()
        {
            var holds = BoardLayouts.Get("P9").Data();
            var low = Create(holds);
            Assert.That(low.MoveTo(holds, Limb.RightHand, 6), Is.False, "reached with low feet");
            Assert.That(low.HoldOf(Limb.RightHand), Is.EqualTo(1), "hand should return to its hold");
            Assert.That(low.State(Limb.RightHand), Is.EqualTo(LimbState.Planted));

            var high = Create(holds);
            Assert.That(high.MoveTo(holds, Limb.RightFoot, 5), Is.True);
            Assert.That(high.MoveTo(holds, Limb.LeftFoot, 4), Is.True);
            Assert.That(high.MoveTo(holds, Limb.RightHand, 6), Is.True, "did not reach with high feet");
        }

        /// <summary>A stretched limb is exactly at its limit, so without a tolerance the last digit decided (90 of 6937 presses).</summary>
        [Test]
        public void PressingAButtonNeverPutsTheOwnHoldOutOfReach()
        {
            string[] boards = { "P6", "P6k", "P7", "P1" };
            var misses = new int[boards.Length];
            Parallel.For(0, boards.Length, k =>
            {
                BoardLayout board = BoardLayouts.Get(boards[k]);
                var random = new System.Random(k);
                ClimberSimulation climber = Create(board);
                for (int round = 0; round < 25; round++)
                {
                    float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                    climber.Hold(new ClimberInput { Selected = (Limb)random.Next(4), Move = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) }, random.Next(20, 80));
                    climber.Hold(default, 30);
                    for (Limb limb = Limb.LeftHand; limb <= Limb.RightFoot; limb++)
                    {
                        if (climber.State(limb) != LimbState.Planted) continue;
                        int own = climber.HoldOf(limb);
                        climber.Hold(new ClimberInput { Selected = limb }, 1);
                        if (climber.ActiveLimb == limb && climber.Candidate != own) misses[k]++;
                        climber.Hold(default, 25);
                    }
                }
            });
            Assert.That(misses, Is.All.Zero);
        }
    }
}
