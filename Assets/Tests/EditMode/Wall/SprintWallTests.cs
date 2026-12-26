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

        /// <summary>What the body does on the way. The knee is the loaded one (median), the feet count up to the gap.</summary>
        sealed class Watched
        {
            const float Low = 3f, Gap = 7f;
            readonly Queue<SkeletonPose> film = new Queue<SkeletonPose>();
            readonly List<float> knees = new List<float>(), lowKnees = new List<float>();
            public VirtualPlayerReport Report;
            public float Jump, Hands = 1f, Feet = 1f;
            public string JumpAt;
            public float Knee => Median(knees);
            public float LowKnee => Median(lowKnees);

            static float Median(List<float> angles) => angles.OrderBy(angle => angle).ElementAt(angles.Count / 2);

            public Watched Climb(BoardLayout way, PlayerStyle player)
            {
                Report = VirtualPlayer.Climb(way, player, watch: Look);
                return this;
            }

            void Look(ClimberSimulation sim)
            {
                var now = new SkeletonPose();
                now.CopyFrom(sim.Pose);
                film.Enqueue(now);
                SkeletonPose last = film.Count > 3 ? film.Dequeue() : film.Peek();
                for (int i = 0; i < 4; i++)
                {
                    float carried = Mathf.Max(Vector3.Distance(now.Root[i], last.Root[i]), Vector3.Distance(now.Tip[i], last.Tip[i]));
                    float jump = Vector3.Distance(now.Middle[i], last.Middle[i]) - carried;
                    if (jump > Jump) (Jump, JumpAt) = (jump, $"{(Limb)i} at {sim.Hips.y:F1} m");
                }
                Hands = Mathf.Min(Hands, Mathf.Min(sim.Energy(Limb.LeftHand), sim.Energy(Limb.RightHand)));
                if (sim.Hips.y > Gap) return;
                int leg = sim.Force(Limb.LeftFoot).magnitude > sim.Force(Limb.RightFoot).magnitude ? 2 : 3;
                float angle = Vector3.Angle(now.Root[leg] - now.Middle[leg], now.End[leg] - now.Middle[leg]);
                knees.Add(angle);
                if (sim.Hips.y < Low) lowKnees.Add(angle);
                Feet = Mathf.Min(Feet, Mathf.Min(sim.Energy(Limb.LeftFoot), sim.Energy(Limb.RightFoot)));
            }
        }

        static Watched[] watched;

        [OneTimeSetUp]
        public void ClimbBothWaysOnce()
        {
            watched = new[] { Easy, Bold }.SelectMany(way => Some, (way, person) => (way, person)).ToArray().AsParallel().AsOrdered()
                .Select(climb => new Watched().Climb(climb.way, PlayerStyle.People[climb.person])).ToArray();
            VirtualPlayerReport[] all = watched.Select(climb => climb.Report).ToArray();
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
        /// A player who does not know the way moves the limbs in any order. With footholds that were too high half of these fell 3 m up.
        /// They take the lower one of two single holds first. The other way round the arms get much more tired.
        /// </summary>
        [Test]
        public void AnyOrderOfLimbsGetsOverTheStart()
        {
            int start = Easy.Moves.ToList().FindIndex(move => move.IsJump) + 3;
            var board = new BoardLayout("test", "", 0f, Easy.Holds, Easy.Moves.Take(start).ToList());
            Watched[] climbs = Enumerable.Range(1, 8).AsParallel().AsOrdered()
                .Select(seed => new Watched().Climb(board, PlayerStyle.People[0].With(style => { style.Order = MoveOrder.Mixed; style.Seed = seed; }))).ToArray();
            foreach (Watched climb in climbs) TestContext.WriteLine($"{climb.Report} hands {climb.Hands:F2}");
            Assert.That(climbs.Select(climb => climb.Report.ReachedTop), Is.All.True);
            Assert.That(climbs.Select(climb => climb.Hands), Is.All.GreaterThan(0.63f));
        }

        /// <summary>One frame of a film is three steps. A knee that flips in a tenth of a second hardly shows in a single step. A flip was 17 cm, a quick hand makes 8.</summary>
        [Test]
        public void KneesAndElbowsDoNotFlip()
        {
            foreach (Watched climb in watched)
                Assert.That(climb.Jump, Is.LessThan(0.1f), $"joint jump in {climb.JumpAt}");
        }

        /// <summary>A wrong foothold can leave the hips next to a foot. The knee has to go around quickly then, but it must not flip (it did, by 17 cm here).</summary>
        [Test]
        public void KneeGoesAroundEvenAfterMistakes()
        {
            Watched climb = new Watched().Climb(Easy, PlayerStyle.PeopleWithMistakes[1]);
            TestContext.WriteLine($"{climb.Report} joint jump {climb.Jump:F2} m, {climb.JumpAt}");
            Assert.That(climb.Report.ReachedTop, Is.True, climb.Report.ToString());
            Assert.That(climb.Jump, Is.LessThan(0.11f), climb.JumpAt);
        }

        /// <summary>With high footholds both hands were at the waist of a standing body, so it walked like a spider on bent legs.</summary>
        [Test]
        public void LegsStandAtTheStart()
        {
            foreach (Watched climb in watched)
            {
                TestContext.WriteLine($"loaded knee {climb.LowKnee:F0} at the start, {climb.Knee:F0} up to the gap, energy of the feet {climb.Feet:F2}");
                Assert.That(climb.LowKnee, Is.GreaterThan(130f), "77-93 with the first layout");
                Assert.That(climb.Knee, Is.GreaterThan(105f));
                Assert.That(climb.Feet, Is.GreaterThan(0.87f), "a crouch tires the thighs");
            }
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
            Assert.That(climb.JointJump, Is.LessThan(0.05f), climb.ToString());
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
