using System.Linq;
using ClimbingSim.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>A block squeezed between the thumb and the fingers. It has no top and no bottom, and it is weaker when it is narrow.</summary>
    [Category(Group.Holds)]
    public class PinchTests
    {
        static readonly HoldKind[] Pinches = { HoldKind.PinchWide, HoldKind.PinchNarrow };

        static HoldTrial Trial(HoldKind kind) => HoldTrial.Get(HoldLab.Get(kind));

        static float Hand(HoldKind kind) => HoldCatalog.Get(kind).Data.HandCapacity;

        /// <summary>The same block again after half a turn. With one direction for all holds it pushed the climber down.</summary>
        [Test]
        public void UpsideDownIsTheSameHold([ValueSource(nameof(Pinches))] HoldKind kind)
        {
            HoldTrial trial = Trial(kind);
            const int half = HoldTrial.Turns / 2;
            for (int turn = 0; turn < half; turn++)
                Assert.That(trial.Dial[turn + half], Is.EqualTo(trial.Dial[turn]).Within(0.01f), trial.ToString());
            Assert.That(trial.Dial[0], Is.LessThan(1.01f * trial.Dial.Min()), "best when it stands: " + trial);
            Assert.That(trial.Dial[2], Is.GreaterThan(1.15f * trial.Dial[0]), "worst when it lies flat: " + trial);
        }

        /// <summary>Tilted over the horizontal it changes its end, and lying flat it pushes every hand away from the body.</summary>
        [Test]
        public void ItNeverPushesDown([Values(Limb.LeftHand, Limb.RightHand, Limb.LeftFoot, Limb.RightFoot)] Limb limb)
        {
            for (int turn = 0; turn < 360; turn += 15)
            {
                Vector3 way = new HoldPlacement(HoldKind.PinchWide, 0f, 0f, turn).ToData().DirectionFor(limb);
                Assert.That(way.y, Is.GreaterThan(-1e-4f), $"{turn}: {way}");
                if (turn % 180 == 90) Assert.That(way.x * limb.Side(), Is.EqualTo(1f).Within(1e-4f), $"{turn}: {way}");
            }
            Vector3 other = new HoldPlacement(HoldKind.Edge, 0f, 0f, 180f).ToData().DirectionFor(limb);
            Assert.That(other.y, Is.EqualTo(-1f).Within(1e-4f), "an edge upside down");
        }

        /// <summary>Measured: a wide pinch gives 6-19% less than a jug and a narrow one 31-46% less (docs/development/chwyty/badania.md).</summary>
        [Test]
        public void WidthDecidesHowHardItIs()
        {
            Assert.That(1f - Hand(HoldKind.PinchWide) / Hand(HoldKind.Jug), Is.InRange(0.06f, 0.19f));
            Assert.That(1f - Hand(HoldKind.PinchNarrow) / Hand(HoldKind.Jug), Is.InRange(0.31f, 0.46f));
            // The approved order.
            float[] steep = new[] { HoldKind.MiniJug, HoldKind.PinchWide, HoldKind.Edge, HoldKind.PinchNarrow }.Select(kind => Trial(kind).OneHandSteep).ToArray();
            Assert.That(steep, Is.Ordered, string.Join(" ", steep));
            Assert.That(Trial(HoldKind.PinchNarrow).OneHandSteep, Is.InRange(Trial(HoldKind.Pocket3).OneHandSteep, 0.85f));
        }

        /// <summary>On an edge the hand hangs from the fingers. A block is taken from the front, with the palm before its middle.</summary>
        [Test]
        public void HandClosesAroundTheBlockFromTheFront([ValueSource(nameof(Pinches))] HoldKind kind)
        {
            Vector3 wrist = Wrist(kind), hanging = Wrist(HoldKind.Edge);
            Bounds block = Parts(kind).Single(part => part.name == "Shape").bounds;
            Assert.That(wrist.y, Is.InRange(-0.055f, 0f), "at the height of the block");
            Assert.That(hanging.y, Is.LessThan(wrist.y - 0.02f), "an edge");
            Assert.That(wrist.z, Is.GreaterThan(block.size.z + 0.02f), "the wrist is inside of the block");
        }

        [Test]
        public void BlockHasTheWidthOfItsCard([ValueSource(nameof(Pinches))] HoldKind kind)
        {
            Renderer[] parts = Parts(kind);
            Vector3 size = parts.Single(part => part.name == "Shape").transform.localScale;
            Assert.That(size.x, Is.EqualTo(kind == HoldKind.PinchWide ? 0.08f : 0.035f).Within(1e-4f));
            Assert.That(size.y, Is.GreaterThan(BodyModel.Hand), "it has to be seen above and below the hand");
            // A bright strip on both sides: this is where the hand presses.
            float[] strips = parts.Where(part => part.name != "Shape").Select(part => part.transform.localPosition.x).OrderBy(x => x).ToArray();
            Assert.That(strips, Is.EqualTo(new[] { -size.x / 2f, size.x / 2f }).Within(1e-4f));
        }

        static Renderer[] Parts(HoldKind kind) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Holds/{kind}.prefab").GetComponent<Hold>().GetComponentsInChildren<Renderer>();

        static Vector3 Wrist(HoldKind kind)
        {
            SkeletonPose pose = HoldTrial.Rest(HoldLab.Get(kind), right: -1).Pose;
            return pose.End[0] - pose.Tip[0];
        }
    }
}
