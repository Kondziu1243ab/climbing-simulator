using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The body has weight: it rests, sags, follows, and nothing moves it for free.</summary>
    [Category(Group.Body)]
    public class WeightTests
    {
        [Test]
        public void RestingBodyIsStill()
        {
            ClimberSimulation sim = Create("P1").Wait(2f);
            Vector3 min = sim.Hips, max = sim.Hips;
            sim.Wait(2f, () => { min = Vector3.Min(min, sim.Hips); max = Vector3.Max(max, sim.Hips); });
            Assert.That((max - min).magnitude, Is.LessThan(0.01f));
        }

        /// <summary>The test against floating: forces on the holds must explain every acceleration of the body.</summary>
        [Test]
        public void HoldsCarryEveryMovementOfTheBody()
        {
            Ascent climb = Ascents.Get("P1", Tempo.Calm);
            TestContext.WriteLine($"moved {climb.Moved:F3}, unexplained {climb.Levitation:F3} body weights");
            Assert.That(climb.Moved, Is.GreaterThan(0.05f), "the body must really move");
            Assert.That(climb.Levitation, Is.LessThan(0.05f), "body weights that come from nowhere");
            Assert.That(climb.Report.MaxUse, Is.GreaterThan(1.3f * climb.RestUse), "moving must cost more than standing");
        }

        [TestCase(100), TestCase(101)]
        public void LiftingAFootDropsTheBodyAndItRecovers(int waitSteps)
        {
            var sim = Create("P1");
            for (int i = 0; i < waitSteps; i++) sim.Step(default, Dt);
            float start = sim.Hips.y, lowest = start;
            var input = new ClimberInput { Selected = Limb.RightFoot };
            for (int i = 0; i < 200; i++)
            {
                sim.Step(input, Dt);
                lowest = Mathf.Min(lowest, sim.Hips.y);
            }
            Assert.That(start - lowest, Is.InRange(0.02f, 0.055f), "weight must be visible");
            Assert.That(sim.Velocity.magnitude, Is.LessThan(0.05f), "body must settle");
        }

        [Test]
        public void HipStickMovesHipsOnlyWhenEnabled()
        {
            foreach (bool enabled in new[] { true, false })
            {
                ClimberSimulation sim = Create(BoardLayouts.Get("P1").Data(), tuning: new ClimberTuning { fatigue = false, canFall = false, hipStick = enabled }).Wait(1f);
                float start = sim.Hips.x;
                for (int i = 0; i < 100; i++) sim.Step(new ClimberInput { Move = Vector2.right }, Dt);
                Assert.That(sim.Hips.x - start, enabled ? Is.GreaterThan(0.08f) : Is.LessThan(0.02f));
            }
        }

        [Test]
        public void OverhangCanBeClimbedAndHeldStill()
        {
            var holds = BoardLayouts.Get("P1").Data();
            var sim = Create(holds, 30f);
            Assert.That(sim.Up.z, Is.EqualTo(-0.5f).Within(0.001f), "gravity must pull away from the wall");
            for (int k = 1; k <= 2; k++)
                foreach (Limb limb in new[] { Limb.RightFoot, Limb.RightHand, Limb.LeftFoot, Limb.LeftHand })
                    Assert.That(sim.MoveTo(holds, limb, 4 * k + (int)limb), Is.True, $"row {k}, {limb}");
            var lifted = new ClimberInput { Selected = Limb.RightFoot };
            for (int i = 0; i < 200; i++) sim.Step(lifted, Dt);
            Vector3 hips = sim.Hips;
            for (int i = 0; i < 100; i++)
            {
                sim.Step(lifted, Dt);
                Assert.That((sim.Hips - hips).magnitude, Is.LessThan(0.02f), "body must not shake on three good holds");
            }
        }

        /// <summary>The way onto the first side holds of the main wall, one move right after another.</summary>
        [Test]
        public void BodyGetsReadyWhileALimbIsOnItsWayToAHold()
        {
            const int first = 52;
            BoardLayout wall = SpeedWall.Layout;
            var start = wall.Start.ToArray();
            foreach (ClimbMove move in wall.Moves.Take(first)) start[(int)move.Limb] = move.Hold;
            List<HoldData> holds = wall.Data();
            ClimberSimulation sim = Create(holds, start: start).Wait(1f);
            var hasty = new VirtualPlayer(holds, wall.Moves.Skip(first).Take(8).ToList(), new PlayerStyle { Pace = 0f, Settle = 0f, AirTime = 0.8f });
            while (!hasty.Done) hasty.Step(sim, Dt);
            Assert.That(hasty.Report.Done, Is.EqualTo(8));
            Assert.That(hasty.Report.GraceUsed, Is.LessThan(0.3f));
        }

        /// <summary>The same on the left and on the right, so the body has no reason to lean to a side (puzzles 1 and 6).</summary>
        [TestCase(HoldKind.Jug, 1.1f, HoldKind.Foothold), TestCase(HoldKind.Jug, 1.5f, HoldKind.Foothold)]
        [TestCase(HoldKind.SmallEdge, 1.1f, HoldKind.Foothold), TestCase(HoldKind.SmallEdge, 1.4f, HoldKind.Foothold)]
        [TestCase(HoldKind.Jug, 1.5f, HoldKind.Smear)]
        public void BodyRestsInTheMiddleOfSymmetricHolds(HoldKind hand, float height, HoldKind foot)
        {
            ClimberSimulation sim = Create(Station(hand, 0.2f, height, foot)).Wait(3f);
            Assert.That(sim.Hips.x, Is.EqualTo(0f).Within(0.03f));
            Assert.That(sim.Bend(Limb.LeftFoot), Is.EqualTo(sim.Bend(Limb.RightFoot)).Within(5f), "knees");
        }

        /// <summary>The owner asked why the other leg is not straight. On good holds nothing makes the body crouch.</summary>
        [TestCase(1.1f), TestCase(1.3f), TestCase(1.5f)]
        public void ClimberStandsOnStraightLegsUnderGoodHolds(float height)
        {
            ClimberSimulation sim = Create(Station(HoldKind.Jug, 0.2f, height, HoldKind.Foothold)).Wait(3f);
            Assert.That(Mathf.Min(sim.Bend(Limb.LeftFoot), sim.Bend(Limb.RightFoot)), Is.GreaterThan(140f));
        }
    }
}
