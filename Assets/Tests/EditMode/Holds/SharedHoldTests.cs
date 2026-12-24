using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Two hands on one hold, and changing hands on it.</summary>
    [Category(Group.Holds)]
    public class SharedHoldTests
    {
        const int Shared = 1, Next = 4;

        /// <summary>The right hand is on a hold in the middle. The left one is lower at the side, and there is one more hold above.</summary>
        static List<HoldData> Wall(HoldKind kind, float turn = 0f)
        {
            List<HoldData> holds = Station(new HoldPlacement(HoldKind.Jug, -0.25f, 1.3f), new HoldPlacement(kind, 0f, 1.6f, turn));
            holds.Add(new HoldPlacement(HoldKind.Jug, 0.25f, 1.9f).ToData());
            return holds;
        }

        [TestCase(HoldKind.Jug, 0f), TestCase(HoldKind.Edge, 0f), TestCase(HoldKind.SloperEasy, 0f), TestCase(HoldKind.Sloper, 0f), TestCase(HoldKind.Jug, 45f), TestCase(HoldKind.Jug, -90f)]
        public void HandsChangeOnOneHold(HoldKind kind, float turn)
        {
            List<HoldData> holds = Wall(kind, turn);
            ClimberSimulation sim = Create(holds).Wait(2f);
            Vector3 before = sim.Tip(Limb.RightHand);
            Assert.That(before, Is.EqualTo(holds[Shared].Position), "alone the hand is in the middle");
            float fastest = 0f, grace = 0f;
            string damage = null;
            void Watch()
            {
                fastest = Mathf.Max(fastest, Vector3.Distance(sim.Tip(Limb.RightHand), before) / Dt);
                before = sim.Tip(Limb.RightHand);
                grace = Mathf.Max(grace, sim.GraceUsed);
                damage ??= sim.Damage(holds) ?? sim.BadJoint();
            }

            Assert.That(sim.MoveTo(holds, Limb.LeftHand, Shared, Watch), "the second hand does not fit");
            Vector3 left = sim.Tip(Limb.LeftHand), right = sim.Tip(Limb.RightHand);
            Assert.That(sim.HoldOf(Limb.LeftHand), Is.EqualTo(sim.HoldOf(Limb.RightHand)));
            Assert.That(Vector3.Distance(left, right), Is.EqualTo(0.08f).Within(0.001f), "the hands are in each other");
            if (Mathf.Abs(turn) < 90f) Assert.That(left.x, Is.LessThan(right.x - 0.05f), "the hands are crossed");
            Assert.That(fastest, Is.GreaterThan(0.05f).And.LessThan(0.5f), "the first hand should slide aside, not jump");
            Assert.That(grace, Is.LessThan(0.03f), "the balance may be missing for a step or two when the body sets off, but not longer");

            // The first hand goes on, the second one stays where it is.
            Assert.That(sim.MoveTo(holds, Limb.RightHand, Next, () => damage ??= sim.Damage(holds) ?? sim.BadJoint()));
            Assert.That(sim.HoldOf(Limb.LeftHand), Is.EqualTo(Shared));
            Assert.That(sim.State(Limb.LeftHand), Is.EqualTo(LimbState.Planted));
            Assert.That(sim.Tip(Limb.LeftHand), Is.EqualTo(left));
            Assert.That(damage, Is.Null);
        }

        [TestCase(HoldKind.MiniJug), TestCase(HoldKind.SmallEdge), TestCase(HoldKind.Pocket3), TestCase(HoldKind.Pocket2),
         TestCase(HoldKind.PinchWide), TestCase(HoldKind.PinchNarrow)]
        public void SmallHoldHasRoomForOneHand(HoldKind kind)
        {
            List<HoldData> holds = Wall(kind);
            ClimberSimulation sim = Create(holds).Wait(1f);
            float nearest = float.MaxValue;
            bool moved = sim.MoveTo(holds, Limb.LeftHand, Shared, () =>
            {
                Assert.That(sim.Candidate, Is.Not.EqualTo(Shared), "offered a hold of the other hand");
                nearest = Mathf.Min(nearest, Vector2.Distance(sim.Aim, holds[Shared].Position));
            });
            Assert.That(nearest, Is.LessThan(0.05f), "the hand must really aim at it");
            Assert.That(moved, Is.False);
            Assert.That(sim.HoldOf(Limb.LeftHand), Is.Zero);
        }

        /// <summary>A hand that comes back to its hold finds the other one there. Both have to end at the sides.</summary>
        [Test]
        public void HandComesBackToAHoldTakenInTheMeantime()
        {
            List<HoldData> holds = Wall(HoldKind.Jug);
            ClimberSimulation sim = Create(holds).Wait(1f);
            sim.MoveTo(holds, Limb.LeftHand, Shared);
            var away = new ClimberInput { Selected = Limb.RightHand, Move = new Vector2(1f, 0f) };
            sim.Hold(away, 30);
            Assert.That(sim.Candidate, Is.LessThan(0));
            sim.Wait(0.5f);
            Assert.That(sim.HoldOf(Limb.RightHand), Is.EqualTo(Shared));
            Assert.That(sim.Tip(Limb.RightHand).x - sim.Tip(Limb.LeftHand).x, Is.EqualTo(0.08f).Within(0.001f));
        }

        /// <summary>Between a free hold and the one under the other hand the magnet takes the free one, even if it is a bit further.</summary>
        [Test]
        public void MagnetPrefersAFreeHold()
        {
            List<HoldData> holds = Wall(HoldKind.Jug);
            const float between = -0.09f;
            holds.Add(new HoldPlacement(HoldKind.Jug, 2f * between - 0.04f, 1.6f).ToData());
            ClimberSimulation sim = Create(holds).Wait(1f);
            // The aim is 3 cm closer to the shared hold, where the place for the left hand is 4 cm to the left of the middle.
            for (int i = 0; i < 100; i++)
            {
                Vector2 offset = new Vector2(between - 0.025f, 1.6f) - (Vector2)sim.Aim;
                sim.Step(new ClimberInput { Selected = Limb.LeftHand, Move = i == 0 ? Vector2.zero : Vector2.ClampMagnitude(offset * 12f, 1f) }, Dt);
            }
            Assert.That(sim.Candidate, Is.EqualTo(holds.Count - 1));
        }
    }
}
