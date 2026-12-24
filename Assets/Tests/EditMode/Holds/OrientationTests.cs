using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The same hold turned another way must be harder, and leaning must help.</summary>
    [Category(Group.Holds)]
    public class OrientationTests
    {
        /// <param name="helper">Without it the hips stay where the stick puts them.</param>
        static ClimberSimulation Rest(IEnumerable<HoldData> holds, Vector2 lean = default, float helper = 1f) =>
            Create(holds.ToList(), BoardLayouts.Get("P4").Overhang, tuning: new ClimberTuning { fatigue = false, canFall = false, hipAssist = helper })
                .Wait(3f).Hold(new ClimberInput { Move = lean }, 200);

        /// <summary>Station of P4 with the hold turned by 45 degrees times the number.</summary>
        static IEnumerable<HoldData> Clock(int k) => BoardLayouts.Get("P4").Data().Skip(4 * k).Take(4);

        /// <summary>The body stands on its legs and moves to where the hold is good, so a side pull costs it only a little.</summary>
        [Test]
        public void EdgeTurnedAwayIsHarder()
        {
            float[] use = Enumerable.Range(0, 5).AsParallel().AsOrdered().Select(k => Rest(Clock(k)).HandUse()).ToArray();
            string dial = string.Join("  ", use.Select((value, k) => $"{45 * k}°={value:F2}"));
            TestContext.WriteLine(dial);
            Assert.That(use[1], Is.LessThan(1.3f * use[0]), dial);
            Assert.That(use[2], Is.GreaterThan(1.05f * use[0]), dial);
            for (int k = 3; k < 5; k++) Assert.That(use[k], Is.GreaterThan(1.25f * use[0]), dial);
        }

        [Test]
        public void UnderclingIsBetterWithHighHips()
        {
            List<HoldData> holds = Station(new HoldPlacement(HoldKind.Edge, -0.25f, 1f, 180f), new HoldPlacement(HoldKind.Edge, 0.25f, 1f, 180f));
            ClimberSimulation high = Rest(holds, Vector2.up, 0f), low = Rest(holds, Vector2.down, 0f);
            Assert.That(high.Hips.y, Is.GreaterThan(low.Hips.y + 0.2f));
            Assert.That(high.Quality(Limb.RightHand), Is.GreaterThan(low.Quality(Limb.RightHand) + 0.2f));
            Assert.That(high.HandUse(), Is.LessThan(0.85f * low.HandUse()));
        }

        /// <summary>The hips must find it on their own, above the place where they rest under a normal hold.</summary>
        [Test]
        public void BodyRisesUnderAnUpsideDownHold()
        {
            float[] height = new[] { 0, 4 }.AsParallel().AsOrdered().Select(k => Rest(Clock(k)).Hips.y).ToArray();
            Assert.That(height[1], Is.GreaterThan(height[0] + 0.1f));
        }

        [Test]
        public void LeaningAwayFromASideHoldImprovesIt()
        {
            // The right hold pushes to the right, so the body has to hang to the left of it.
            List<HoldData> holds = Station(new HoldPlacement(HoldKind.Jug, -0.25f, 1.5f), new HoldPlacement(HoldKind.Side, 0.25f, 1.5f));
            float none = Rest(holds, Vector2.zero, 0f).Quality(Limb.RightHand);
            Assert.That(Rest(holds, Vector2.left, 0f).Quality(Limb.RightHand), Is.GreaterThan(none + 0.05f));
            Assert.That(Rest(holds, Vector2.right, 0f).Quality(Limb.RightHand), Is.LessThan(none - 0.05f));
        }

        [Test]
        public void CandidateShowsItsQualityBeforeTheGrab()
        {
            foreach (float rotation in new[] { 0f, 180f })
            {
                List<HoldData> data = Station(new HoldPlacement(HoldKind.Jug, -0.25f, 1.5f), new HoldPlacement(HoldKind.Jug, 0.25f, 1.5f));
                data.Add(new HoldPlacement(HoldKind.Edge, 0.4f, 1.8f, rotation).ToData());
                ClimberSimulation sim = Create(data);
                for (int i = 0; i < 100 && sim.Candidate != 4; i++)
                {
                    Vector2 stick = i == 0 ? Vector2.zero : Vector2.ClampMagnitude((data[4].Position - sim.Aim) * 12f, 1f);
                    sim.Step(new ClimberInput { Selected = Limb.RightHand, Move = stick }, Dt);
                }
                Assert.That(sim.Candidate, Is.EqualTo(4));
                Assert.That(sim.CandidateQuality, rotation == 0f ? Is.GreaterThan(0.9f) : Is.LessThan(0.5f));
            }
        }
    }
}
