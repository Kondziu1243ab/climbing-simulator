using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>
    /// The sidepull, the gaston and the undercling. The last two are only turned holds: another grip and another difficulty have to come
    /// from the direction alone, without any rule for them.
    /// </summary>
    [Category(Group.Holds)]
    public class GripTests
    {
        static readonly HoldUse Jug = HoldLab.Get(HoldKind.Jug), Edge = HoldLab.Get(HoldKind.Edge), Side = HoldLab.Get(HoldKind.Side),
            Gaston = Named("Gaston"), JugUndercling = Named("JugUndercling"), EdgeUndercling = Named("EdgeUndercling");

        static HoldUse Named(string name) => HoldLab.Uses.Single(use => use.Name == name);

        /// <summary>From the fingertips to the wrist of the only hand that holds on, with x pointing away from the body.</summary>
        static Vector3 Wrist(HoldUse use, float height = 1.5f) => Outwards(HoldTrial.Rest(use, right: -1, height: height).Pose, pose => pose.End[0] - pose.Tip[0]);

        static Vector3 Elbow(HoldUse use) => Outwards(HoldTrial.Rest(use, right: -1).Pose, pose => pose.Middle[0] - pose.Root[0]);

        static Vector3 Outwards(SkeletonPose pose, System.Func<SkeletonPose, Vector3> part) =>
            Vector3.Scale(part(pose), new Vector3(Limb.LeftHand.Side(), 1f, 1f));

        [Test]
        public void SidepullIsTakenFromTheInsideAndGastonFromTheOutside()
        {
            Assert.That(Wrist(Side).x, Is.LessThan(-0.05f), "sidepull");
            Assert.That(Wrist(Gaston).x, Is.GreaterThan(0.05f), "gaston");
            Assert.That(Mathf.Abs(Wrist(Jug).x), Is.LessThan(0.03f), "jug");
        }

        [Test]
        public void GastonLiftsTheElbow()
        {
            Assert.That(Elbow(Gaston).y, Is.GreaterThan(0f), "below the shoulder");
            Assert.That(Elbow(Gaston).y, Is.GreaterThan(Elbow(Side).y + 0.1f));
        }

        /// <summary>A hand hangs down from a jug. To push up from below it has to come to the hold level.</summary>
        [Test]
        public void HandDoesNotHangFromAnUndercling()
        {
            Assert.That(Wrist(Jug).y, Is.LessThan(-0.05f), "jug");
            Assert.That(Wrist(JugUndercling).y, Is.GreaterThan(-0.02f), "undercling on a jug");
            Assert.That(Wrist(EdgeUndercling).y, Is.GreaterThan(-0.02f), "undercling on an edge");
            // Straight up from the hold the wrist would have to bend by 60 degrees in front of the belly.
            Assert.That(Wrist(EdgeUndercling, HoldTrial.Belly).y, Is.InRange(0.01f, 0.06f), "in front of the belly");
        }

        [Test]
        public void PushingOutIsHarderThanPullingIn()
        {
            HoldTrial side = HoldTrial.Get(Side), gaston = HoldTrial.Get(Gaston);
            Assert.That(gaston.BothHands, Is.GreaterThan(1.1f * side.BothHands), $"{side}\n{gaston}");
            Assert.That(gaston.OneHandSteep, Is.GreaterThan(1.1f * side.OneHandSteep), $"{side}\n{gaston}");
        }

        /// <summary>The other way round than a hold that pushes up: that one is the easier the higher it is.</summary>
        [Test]
        public void UnderclingIsBestInFrontOfTheBelly()
        {
            HoldTrial edge = HoldTrial.Get(Edge), under = HoldTrial.Get(EdgeUndercling);
            Assert.That(under.OneHandHigh, Is.GreaterThan(1.5f * under.OneHandLow), under.ToString());
            Assert.That(edge.OneHandHigh, Is.LessThan(edge.OneHandLow), edge.ToString());
        }

        /// <summary>On an overhang the body hangs below the hold. Only the depth of a jug still holds then.</summary>
        [Test]
        public void SteepWallNeedsAJugForAnUndercling()
        {
            Assert.That(HoldTrial.Get(EdgeUndercling).OneHandSteep, Is.GreaterThan(1f));
            Assert.That(HoldTrial.Get(JugUndercling).OneHandSteep, Is.LessThan(0.7f));
        }
    }
}
