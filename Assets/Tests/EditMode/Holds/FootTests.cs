using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Who may use a hold, what a foot does on the holds that hands have left, and how it is put on them.</summary>
    [Category(Group.Holds)]
    public class FootTests
    {
        static HoldTrial Trial(HoldKind kind) => HoldTrial.Get(HoldLab.Get(kind));

        /// <summary>From the toes to the ankle of the left foot, at rest under two low jugs: a straight leg would pull the heel up on any hold.</summary>
        static Vector3 Ankle(HoldKind foot)
        {
            SkeletonPose pose = Create(Station(HoldKind.Jug, 0.25f, 1.1f, foot)).Wait(3f).Pose;
            return pose.End[2] - pose.Tip[2];
        }

        [Test]
        public void FootStandsOnTheHoldThatTheHandHasLeft()
        {
            var holds = new[]
            {
                new HoldPlacement(HoldKind.Jug, -0.25f, 1.5f), new HoldPlacement(HoldKind.Jug, 0.3f, 0.9f),
                new HoldPlacement(HoldKind.Foothold, -0.2f, 0.1f), new HoldPlacement(HoldKind.Foothold, 0.2f, 0.1f), new HoldPlacement(HoldKind.Jug, 0.25f, 1.5f)
            }.Select(hold => hold.ToData()).ToList();
            ClimberSimulation climber = Create(holds).Wait(1f);
            Assert.That(climber.MoveTo(holds, Limb.RightFoot, 1), Is.False, "on the fingers of the right hand");
            Assert.That(climber.MoveTo(holds, Limb.RightHand, 4), Is.True, "the hand goes up");
            Assert.That(climber.MoveTo(holds, Limb.RightFoot, 1), Is.True, "the hold is free now");
            Assert.That(climber.Force(Limb.RightFoot).y, Is.GreaterThan(0.1f), "the foot carries");
            Assert.That(climber.MoveTo(holds, Limb.RightHand, 1), Is.False, "a hand under a shoe");
            Assert.That(climber.Damage(holds), Is.Null);
        }

        [Test]
        public void HandDoesNotTakeAFoothold([Values(HoldKind.Foothold, HoldKind.SmallFoothold, HoldKind.Smear)] HoldKind foothold)
        {
            var holds = Station(HoldKind.Jug, 0.25f, 1.5f);
            holds.Add(new HoldPlacement(foothold, 0.3f, 1.2f).ToData());
            Assert.That(Create(holds).Wait(1f).MoveTo(holds, Limb.RightHand, 4), Is.False);
        }

        /// <summary>On an edge the climber stands on the toes. A flat wall holds only the pressed front of the shoe, so the heel goes down.</summary>
        [Test]
        public void HeelIsUpOnAnEdgeAndDownOnAFlatWall()
        {
            foreach (HoldKind edge in new[] { HoldKind.Foothold, HoldKind.SmallFoothold, HoldKind.Jug, HoldKind.Edge })
                Assert.That(Ankle(edge).y, Is.GreaterThan(0.02f), edge.ToString());
            Assert.That(Ankle(HoldKind.Smear).y, Is.LessThan(-0.02f), "smear");
        }

        /// <summary>The approved rule: a jug is as good as a large foothold, an edge and an easy sloper about as good as a small one. A steep sloper, the pockets and the pinches are worse, a sidepull as bad as a smear.</summary>
        [Test]
        public void HandHoldsAreGoodFootholdsWhenTheyAreDeep()
        {
            float large = Trial(HoldKind.Foothold).OneHand, small = Trial(HoldKind.SmallFoothold).OneHand, smear = Trial(HoldKind.Smear).OneHand;
            Assert.That(Trial(HoldKind.Jug).AsStep, Is.LessThan(1.1f * large), "jug");
            Assert.That(Trial(HoldKind.Edge).AsStep, Is.InRange(large, 1.1f * small), "edge");
            Assert.That(Trial(HoldKind.SloperEasy).AsStep, Is.InRange(large, 1.1f * small), "easy sloper");
            Assert.That(Trial(HoldKind.Sloper).AsStep, Is.InRange(1.1f * small, 0.9f * smear), "steep sloper");
            // Only the tip of the shoe fits into a hole for fingers.
            Assert.That(Trial(HoldKind.Pocket3).AsStep, Is.InRange(1.1f * small, 0.9f * smear), "three-finger pocket");
            Assert.That(Trial(HoldKind.Pocket2).AsStep, Is.InRange(1.1f * Trial(HoldKind.Pocket3).AsStep, 0.9f * smear), "two-finger pocket");
            Assert.That(Trial(HoldKind.PinchWide).AsStep, Is.InRange(1.1f * small, 0.9f * smear), "wide pinch");
            Assert.That(Trial(HoldKind.PinchNarrow).AsStep, Is.InRange(1.1f * Trial(HoldKind.PinchWide).AsStep, 0.9f * smear), "narrow pinch");
            // It pushes to the side, so there is hardly anything to stand on.
            Assert.That(Trial(HoldKind.Side).AsStep, Is.GreaterThan(0.9f * smear), "sidepull");
        }
    }
}
