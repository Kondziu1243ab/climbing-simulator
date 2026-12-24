using System.Linq;
using ClimbingSim.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>A pocket is an edge for some of the fingers. How many of them fit decides everything.</summary>
    [Category(Group.Holds)]
    public class PocketTests
    {
        const float Finger = 0.018f;

        static HoldTrial Trial(HoldKind kind) => HoldTrial.Get(HoldLab.Get(kind));

        /// <summary>Measured: three fingers pull with 87-89% of the force of a half crimp (docs/development/chwyty/badania.md).</summary>
        [Test]
        public void ThreeFingersAreAlmostAnEdge()
        {
            HoldTrial edge = Trial(HoldKind.Edge), small = Trial(HoldKind.SmallEdge), three = Trial(HoldKind.Pocket3);
            Assert.That(three.Use.Spec.Data.HandCapacity / edge.Use.Spec.Data.HandCapacity, Is.InRange(0.86f, 0.9f));
            Assert.That(three.OneHand, Is.InRange(0.95f * edge.OneHand, 1.1f * edge.OneHand), $"{edge}\n{three}");
            Assert.That(three.OneHandSteep, Is.InRange(edge.OneHandSteep, small.OneHandSteep), $"{edge}\n{three}\n{small}");
        }

        /// <summary>Approved with the list of holds: after the steep sloper the hardest one, but it still holds on an overhang.</summary>
        [Test]
        public void TwoFingersHoldForAMomentOnly()
        {
            HoldTrial two = Trial(HoldKind.Pocket2);
            HoldTrial[] others = HoldTrial.All.Where(trial => trial.Use.IsType && !trial.Use.OnFeet && trial != two).ToArray();
            Assert.That(others.Where(trial => trial.OneHand > two.OneHand).Select(trial => trial.Use.Spec.Kind), Is.EqualTo(new[] { HoldKind.Sloper }));
            Assert.That(two.OneHandSteep, Is.InRange(0.8f, 0.97f), two.ToString());
            Assert.That(two.Dial.Skip(2).Take(4), Is.All.GreaterThan(0.8f), "only straight down: " + two);
        }

        /// <summary>Seen from the front there is an empty way to the wall for the right number of fingers, with the block around it.</summary>
        [TestCase(HoldKind.Pocket3, 3), TestCase(HoldKind.Pocket2, 2)]
        public void FingersGoIntoTheHole(HoldKind kind, int fingers)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Holds/{kind}.prefab");
            Bounds[] parts = prefab.GetComponentsInChildren<Renderer>().Select(part => new Bounds(part.transform.localPosition, part.transform.localScale)).ToArray();
            // Near the wall, but in front of the dark bottom. The fingertips are at the origin.
            bool Free(float x, float y) => !parts.Any(part => part.Contains(new Vector3(x, y, -0.01f)));
            float edge = fingers * Finger / 2f;
            Assert.That(Free(-edge, Finger / 2f) && Free(0f, Finger / 2f) && Free(edge, Finger / 2f), "the fingers do not fit");
            float next = edge + Finger / 2f;
            Assert.That(Free(-next, Finger / 2f) || Free(next, Finger / 2f), Is.False, "there is room for one more finger");
            Assert.That(Free(0f, -0.01f) || Free(0f, 0.04f), Is.False, "nothing below or above the fingers");
        }

        [Test]
        public void WholeBlockTakesTheColourOfTheHold([Values(HoldKind.Pocket3, HoldKind.Pocket2)] HoldKind kind)
        {
            GameObject hold = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Holds/{kind}.prefab"));
            try
            {
                hold.GetComponent<Hold>().SetColor(Color.green);
                Assert.That(hold.GetComponentsInChildren<Renderer>().Where(part => !part.HasPropertyBlock()).Select(part => part.name),
                    Is.EquivalentTo(new[] { "Hole", "Lip" }));
            }
            finally
            {
                Object.DestroyImmediate(hold);
            }
        }
    }
}
