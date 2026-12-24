using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The fast one of the two test walls (plan 4.7): good holds, one gap for everybody, and a fork between time and strength.</summary>
    [Category(Group.Wall)]
    public class SprintWallTests
    {
        static readonly BoardLayout Easy = SprintWall.Layout, Bold = Easy.Bold;
        /// <summary>Fast, average, slow hands and slow thinking.</summary>
        static readonly int[] Some = { 0, 5, 6, 7 };

        static VirtualPlayerReport[] easy, bold;

        [OneTimeSetUp]
        public void ClimbBothWaysOnce()
        {
            VirtualPlayerReport[] all = new[] { Easy, Bold }.SelectMany(way => Some, (way, person) => (way, person)).ToArray().AsParallel().AsOrdered()
                .Select(climb => VirtualPlayer.Climb(climb.way, PlayerStyle.People[climb.person])).ToArray();
            easy = all.Take(Some.Length).ToArray();
            bold = all.Skip(Some.Length).ToArray();
        }

        [Test]
        public void EverybodyReachesTheTopBothWays()
        {
            foreach (VirtualPlayerReport report in easy.Concat(bold))
            {
                TestContext.WriteLine(report);
                Assert.That(report.ReachedTop, Is.True, report.ToString());
                Assert.That(report.Missed, Is.Empty, "every hold has to be in reach at once");
            }
            Assert.That(easy.Select(report => report.Jumps), Is.All.EqualTo(1));
            Assert.That(bold.Select(report => report.Jumps), Is.All.EqualTo(3));
        }

        /// <summary>Otherwise the fork is no decision.</summary>
        [Test]
        public void BoldWaySavesTimeAndCostsStrength()
        {
            for (int i = 0; i < Some.Length; i++)
            {
                Assert.That(bold[i].RunSeconds, Is.LessThan(easy[i].RunSeconds - 1f), $"person {Some[i]}");
                Assert.That(bold[i].RunSeconds, Is.GreaterThan(easy[i].RunSeconds * 0.85f), $"person {Some[i]}");
                Assert.That(bold[i].MinEnergy, Is.LessThan(easy[i].MinEnergy - 0.1f), $"person {Some[i]}");
            }
        }

        /// <summary>All 24 orders of the four limbs from the row below the gap, each move with three attempts.</summary>
        [Test]
        public void NobodyGetsOverTheGapWithoutAJump()
        {
            List<ClimbMove> moves = Easy.Moves.ToList();
            int jump = moves.FindIndex(move => move.IsJump);
            var limbs = new[] { Limb.LeftHand, Limb.RightHand, Limb.LeftFoot, Limb.RightFoot };
            int[] below = limbs.Select(limb => moves.Take(jump).Last(move => move.Hold >= 0 && move.Limb == limb).Hold).ToArray();
            var above = new Dictionary<Limb, int> { [Limb.LeftHand] = moves[jump].Hold, [Limb.RightHand] = moves[jump].Right };
            foreach (ClimbMove foot in moves.Skip(jump + 1).Take(2)) above[foot.Limb] = foot.Hold;
            BoardLayout Gap(IEnumerable<ClimbMove> way) => new BoardLayout("test", "", 0f, Easy.Holds, way.ToList(), start: below);

            VirtualPlayerReport jumped = VirtualPlayer.Climb(Gap(moves.Skip(jump).Take(3)), PlayerStyle.People[0]);
            Assert.That(jumped.ReachedTop, Is.True, jumped.ToString());
            VirtualPlayerReport[] reports = (from a in limbs from b in limbs from c in limbs from d in limbs where new[] { a, b, c, d }.Distinct().Count() == 4
                select Gap(new[] { a, b, c, d }.Select(limb => new ClimbMove(limb, above[limb])))).AsParallel()
                .Select(way => VirtualPlayer.Climb(way, new PlayerStyle { Attempts = 3, Limit = 1.5f }, new ClimberTuning { fatigue = false })).ToArray();
            Assert.That(reports.Length, Is.EqualTo(24));
            Assert.That(reports.Where(report => report.ReachedTop), Is.Empty);
        }

        /// <summary>
        /// People who mix the order of limbs take the lower one of two single holds first. The other way round the arms get much more tired or the body falls.
        /// Some orders are simply wrong here, for example a foot above the own hand. These three are not.
        /// </summary>
        [TestCase(7), TestCase(8), TestCase(9)]
        public void MixedOrderStillGoesFromHoldToHold(int seed)
        {
            BoardLayout start = new BoardLayout("test", "", 0f, Easy.Holds, Easy.Moves.Take(28).ToList());
            VirtualPlayerReport report = VirtualPlayer.Climb(start, PlayerStyle.People[0].With(style => { style.Order = MoveOrder.Mixed; style.Seed = seed; }));
            Assert.That(report.ReachedTop, Is.True, report.ToString());
            Assert.That(report.MinEnergy, Is.GreaterThan(0.85f), report.ToString());
        }

        [Test]
        public void BodyStaysWhole()
        {
            Ascents.Prepare(new[] { Easy.Name }, true, Tempo.Race);
            Ascent climb = Ascents.Tired(Easy.Name, Tempo.Race);
            TestContext.WriteLine(climb);
            Assert.That(climb.Report.ReachedTop, Is.True, climb.ToString());
            Assert.That(climb.Damage, Is.Null);
            Assert.That(climb.BadJoint, Is.Null, climb.ToString());
            Assert.That(climb.JointJump, Is.LessThan(0.06f), climb.ToString());
            Assert.That(climb.ElbowToTorso, Is.GreaterThan(0.13f), "elbow inside the torso");
            Assert.That(climb.HandsCrossed, Is.False);
        }

        /// <summary>On single holds there is seldom a pair to jump to, so jumping whenever possible wins nothing here.</summary>
        [Test]
        public void AlwaysJumpingIsNotFasterThanJumpingWisely()
        {
            float Time(JumpHabit habit) => Some.AsParallel().Select(person => VirtualPlayer.Climb(Easy, PlayerStyle.People[person].With(style => style.Jumps = habit)))
                .Average(report => report.ReachedTop ? report.RunSeconds : 999f);
            Assert.That(Time(JumpHabit.Always), Is.GreaterThan(Time(JumpHabit.Wisely) * 0.98f));
        }
    }
}
