using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Slopers have no edge to hook: friction holds a hand that lies flat on them. How steep they are decides everything.</summary>
    [Category(Group.Holds)]
    public class SloperTests
    {
        static HoldTrial Easy => HoldTrial.Get(HoldLab.Get(HoldKind.SloperEasy));
        static HoldTrial Steep => HoldTrial.Get(HoldLab.Get(HoldKind.Sloper));

        /// <summary>Sine of the angle between the hand and the surface of its hold. Above zero the wrist is in the air, below zero in the hold.</summary>
        static float HandOverSurface(HoldKind kind, float height)
        {
            SkeletonPose pose = HoldTrial.Rest(HoldLab.Get(kind), right: -1, height: height).Pose;
            return Vector3.Dot((pose.End[0] - pose.Tip[0]).normalized, HoldCatalog.Get(kind).Data.Direction.normalized);
        }

        [Test]
        public void PalmLiesOnTheSloper([Values(HoldKind.SloperEasy, HoldKind.Sloper)] HoldKind kind, [Values(HoldTrial.Belly, 1.5f, HoldTrial.Overhead)] float height)
        {
            // The wrist does not bend enough to lie quite flat. It may come down by 15 degrees, because the hold is a dome and falls away under it.
            Assert.That(HandOverSurface(kind, height), Is.InRange(-0.26f, 0.1f));
            // Fingers that hook an edge let the wrist hang below it.
            if (height > 1.4f) Assert.That(HandOverSurface(HoldKind.Edge, height), Is.LessThan(-0.6f), "edge");
        }

        /// <summary>Approved with the list of holds: the steep one is for short hard places on a vertical wall.</summary>
        [Test]
        public void OnlyTheEasyOneHoldsOnAnOverhang()
        {
            Assert.That(Steep.OneHand, Is.InRange(0.7f, 0.95f), Steep.ToString());
            Assert.That(Steep.OneHandSteep, Is.GreaterThan(1.1f), Steep.ToString());
            Assert.That(Easy.OneHandSteep, Is.LessThan(0.8f), Easy.ToString());
        }

        /// <summary>High hips push the hand off a surface that falls away, so one hand is enough only when the body is low.</summary>
        [Test]
        public void SteepOneHoldsOnlyFromBelow()
        {
            Assert.That(Steep.OneHandHigh, Is.LessThan(0.8f), Steep.ToString());
            Assert.That(Steep.OneHandLow, Is.GreaterThan(0.95f), Steep.ToString());
        }
    }
}
