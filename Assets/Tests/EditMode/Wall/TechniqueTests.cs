using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>
    /// Bad technique is allowed, but it is paid with strength. One wall and the same hands every time, only the feet go another way.
    /// Before the thighs counted (plan 3.13) all three ways cost almost the same.
    /// </summary>
    [Category(Group.Wall)]
    public class TechniqueTests
    {
        sealed class Watched
        {
            public VirtualPlayerReport Report;
            /// <summary>The weaker of the two, after every step.</summary>
            public readonly List<float> Hands = new List<float>(), Feet = new List<float>();
            /// <summary>Part of the time with a foot that visibly trembles.</summary>
            public float Trembling;
        }

        static readonly Dictionary<string, Watched> seen = new Dictionary<string, Watched>();

        static Watched Climb(string name, System.Func<BoardLayout> way, ClimberTuning tuning = null)
        {
            if (seen.TryGetValue(name, out Watched climb)) return climb;
            climb = new Watched();
            var feedback = new ClimberFeedback();
            int trembling = 0;
            climb.Report = VirtualPlayer.Climb(way(), new PlayerStyle { Pace = 0f, AirTime = 0.4f }, tuning, watch: sim =>
            {
                climb.Hands.Add(Mathf.Min(sim.Energy(Limb.LeftHand), sim.Energy(Limb.RightHand)));
                climb.Feet.Add(Mathf.Min(sim.Energy(Limb.LeftFoot), sim.Energy(Limb.RightFoot)));
                feedback.Step(sim, 0.01f);
                // The picture shows the square of the signal, below this nobody sees it.
                if (Mathf.Max(feedback.Tremble(Limb.LeftFoot), feedback.Tremble(Limb.RightFoot)) > 0.4f) trembling++;
            });
            climb.Trembling = (float)trembling / climb.Feet.Count;
            TestContext.WriteLine($"{name}: {climb.Report}, feet {climb.Feet.Min():F2} at the end {climb.Feet.Last():F2}, hands {climb.Hands.Min():F2}, trembling {climb.Trembling:P0}");
            return seen[name] = climb;
        }

        static Watched Good => Climb("good", () => TechniqueWall.Good());
        static Watched Spider => Climb("spider", () => TechniqueWall.Spider());

        [Test]
        public void GoodTechniqueIsAlmostFree()
        {
            Assert.That(Good.Report.ReachedTop, Is.True, Good.Report.ToString());
            Assert.That(Good.Feet.Min(), Is.GreaterThan(0.75f));
            Assert.That(Good.Hands.Min(), Is.GreaterThan(0.9f));
            Assert.That(Good.Trembling, Is.LessThan(0.03f), "rested legs do not shake");
        }

        /// <summary>First the legs, then the hands that have to take over.</summary>
        [Test]
        public void SpiderBurnsItsLegsAndThenItsHands()
        {
            Assert.That(Spider.Feet.Min(), Is.LessThan(0.35f));
            Assert.That(Spider.Hands.Min(), Is.LessThan(0.7f));
            int legs = Spider.Feet.FindIndex(energy => energy < 0.7f), hands = Spider.Hands.FindIndex(energy => energy < 0.7f);
            Assert.That(legs, Is.GreaterThan(500), "a few moves in a crouch are for free");
            Assert.That(hands, Is.GreaterThan(legs));
            Assert.That(Spider.Trembling, Is.GreaterThan(0.3f), "the player sees it on the legs");
        }

        /// <summary>It is a way to climb, not a wall in the way: twelve metres on edges, or the whole wall on jugs.</summary>
        [Test]
        public void SpiderIsAllowed()
        {
            int metres = Mathf.RoundToInt(12f / 0.36f);
            Assert.That(Climb("spider, 12 m", () => TechniqueWall.Spider(metres)).Report.ReachedTop, Is.True);
            Assert.That(Climb("spider on jugs", () => TechniqueWall.Spider(kind: HoldKind.Jug)).Report.ReachedTop, Is.True);
        }

        [Test]
        public void StraightLegsGiveTheStrengthBack()
        {
            Watched corrected = Climb("corrected half way", () => TechniqueWall.Corrected(28));
            Assert.That(corrected.Report.ReachedTop, Is.True, corrected.Report.ToString());
            Assert.That(corrected.Feet.Min(), Is.LessThan(0.35f));
            Assert.That(corrected.Feet.Last(), Is.GreaterThan(corrected.Feet.Min() + 0.2f));
        }

        /// <summary>Twenty metres of edges are about as far as a crouch goes. Some paces make it, and whoever falls learns why.</summary>
        [Test]
        public void SpiderThatFallsHearsAboutItsLegs()
        {
            VirtualPlayerReport[] climbs = new[] { 0.3f, 0.4f, 0.5f }.AsParallel().AsOrdered()
                .Select(air => VirtualPlayer.Climb(TechniqueWall.Spider(), new PlayerStyle { Pace = 0f, AirTime = air })).ToArray();
            foreach (VirtualPlayerReport report in climbs) TestContext.WriteLine(report);
            FallReport[] falls = climbs.Where(report => report.Fall.HasValue).Select(report => report.Fall.Value).ToArray();
            Assert.That(falls, Is.Not.Empty);
            Assert.That(falls.Select(fall => fall.Reason), Is.All.EqualTo(FallReason.Bent));
        }

        /// <summary>The whole difference comes from the thighs.</summary>
        [Test]
        public void WithoutTheThighsTheCrouchIsFree()
        {
            Watched free = Climb("spider without muscles", () => TechniqueWall.Spider(), new ClimberTuning { kneeStrength = 1000f });
            Assert.That(free.Report.ReachedTop, Is.True);
            Assert.That(free.Feet.Min(), Is.GreaterThan(0.9f));
        }
    }
}
