using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The end of the grace: the limb that did not hold slips, then the body falls, and the reason is told (plan 3.5).</summary>
    [Category(Group.Body)]
    public class FallTests
    {
        const int Never = -1;

        static ClimberSimulation InGame(List<HoldData> holds, float overhang = 0f, ClimberTuning tuning = null, int[] start = null) =>
            Create(holds, overhang, start, tuning ?? new ClimberTuning());

        /// <summary>Steps until the climber gets to this phase, or Never.</summary>
        static int Until(ClimberPhase phase, ClimberSimulation sim, ClimberInput input, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++)
            {
                sim.Step(input, Dt);
                if (sim.Phase == phase) return i;
            }
            return Never;
        }

        /// <summary>The owner saw a tired right hand and then the left one in the air, and thought that the left one had let go (C17).</summary>
        [TestCase(Limb.LeftHand), TestCase(Limb.RightHand)]
        public void HandThatDidNotHoldLetsGoFirst(Limb holding)
        {
            var lifted = new ClimberInput { Selected = 1 - holding };
            ClimberSimulation sim = InGame(Station(HoldKind.Edge, 0.25f, 1.5f, HoldKind.Smear)).Wait(1f);
            Assert.That(Until(ClimberPhase.Slipping, sim, lifted, 3f), Is.GreaterThan(50));
            Assert.That(sim.LastSlip.Value.Limb, Is.EqualTo(holding));
            Assert.That(sim.LastSlip.Value.Hold, Is.EqualTo((int)holding));
            Assert.That(sim.SlipCount, Is.EqualTo(1));
            Assert.That(sim.State(holding), Is.EqualTo(LimbState.Free));
            Assert.That(sim.State(Limb.LeftFoot), Is.EqualTo(LimbState.Planted), "the rest still tries to hold");
            Assert.That(sim.Fall, Is.Null);

            // Two things that can be seen one after the other: the hand, then the body.
            Assert.That(Until(ClimberPhase.Falling, sim, lifted, 3f) * Dt, Is.InRange(0.25f, 0.5f));
            Assert.That(sim.Fall.Value.Limb, Is.EqualTo(holding), "the first one is still to blame");
            Assert.That(sim.SlipCount, Is.EqualTo(1));
            for (int i = 0; i < 4; i++) Assert.That(sim.State((Limb)i), Is.EqualTo(LimbState.Free));
        }

        [Test]
        public void WithoutTheSlipTheWholeBodyFallsAtOnce()
        {
            ClimberSimulation sim = InGame(Station(HoldKind.Edge, 0.25f, 1.5f, HoldKind.Smear), tuning: new ClimberTuning { limbSlips = false }).Wait(1f);
            Assert.That(Until(ClimberPhase.Falling, sim, LiftRightHand, 3f), Is.GreaterThan(50));
            Assert.That(sim.SlipCount, Is.Zero);
            Assert.That(sim.Fall.Value.Limb, Is.EqualTo(Limb.LeftHand));
        }

        /// <summary>A foot with half of its strength left stood firmly. If it slipped, the player would look for the mistake in the wrong place.</summary>
        [Test]
        public void LimbWithStrengthLeftNeverSlips()
        {
            BoardLayout door = BoardLayouts.Get("P10");
            ClimberSimulation sim = Create(door, new ClimberTuning { hipAssist = 0f });
            float use = 0f;
            for (int i = 0; i < 300 && sim.Phase == ClimberPhase.Holding; i++)
            {
                sim.Step(new ClimberInput { Move = Vector2.right }, Dt);
                if (sim.Phase == ClimberPhase.Holding) use = Enumerable.Range(0, 4).Max(limb => sim.Use((Limb)limb));
            }
            Assert.That(use, Is.LessThan(0.9f), "just before the fall");
            Assert.That(sim.Phase, Is.EqualTo(ClimberPhase.Falling));
            Assert.That(sim.SlipCount, Is.Zero);
            Assert.That(sim.Fall.Value.Limb, Is.Null);
            Assert.That(sim.Fall.Value.Reason, Is.EqualTo(FallReason.OffBalance));
        }

        /// <summary>Two hands with 0.45 of the weight each and no feet: nobody is over the limit, but the weight is not carried.</summary>
        [Test]
        public void TooWeakHoldsEndInAFall()
        {
            List<HoldData> holds = Station(HoldKind.Jug, 0.25f, 1.5f).Take(2).Select(hold =>
            {
                hold.HandCapacity = 0.45f;
                return hold;
            }).ToList();
            ClimberSimulation sim = InGame(holds, tuning: new ClimberTuning { fatigue = false }, start: new[] { 0, 1, -1, -1 });
            float use = 0f;
            for (int i = 0; i < 300 && sim.Phase == ClimberPhase.Holding; i++)
            {
                use = Mathf.Max(use, sim.HandUse());
                sim.Step(default, Dt);
            }
            Assert.That(use, Is.InRange(0.95f, 1.001f));
            Assert.That(sim.LastSlip.Value.Reason, Is.EqualTo(FallReason.WeakHolds));
            Assert.That(Until(ClimberPhase.Falling, sim, default, 1f), Is.Not.EqualTo(Never));
        }

        [Test]
        public void LettingGoWithTheOnlyHandIsAFall()
        {
            ClimberSimulation sim = Create("P10", new ClimberTuning()).Wait(1f);
            Assert.That(Until(ClimberPhase.Falling, sim, new ClimberInput { Selected = Limb.LeftHand }, 1.5f), Is.Not.EqualTo(Never));
            Assert.That(sim.Fall.Value.Reason, Is.EqualTo(FallReason.NoHold));
        }

        /// <summary>One situation for every reason. The player has to agree with it.</summary>
        static IEnumerable<TestCaseData> Reasons()
        {
            TestCaseData Case(string name, FallReason reason, FallReason? also, float overhang, HoldKind foot, HoldPlacement left, HoldPlacement right) =>
                new TestCaseData(reason, also, overhang, foot, left, right).SetName($"{nameof(ReasonIsTheOneThatThePlayerSees)}({name})");
            HoldPlacement Left(HoldKind kind, float turn = 0f) => new HoldPlacement(kind, -0.25f, 1.5f, turn);
            HoldPlacement Right(HoldKind kind, float turn = 0f) => new HoldPlacement(kind, 0.25f, 1.5f, turn);
            yield return Case("edge upside down", FallReason.BadAngle, null, 15f, HoldKind.Foothold, Left(HoldKind.Edge, 180f), Right(HoldKind.Jug));
            yield return Case("long hang on one hand", FallReason.Tired, null, 0f, HoldKind.Foothold, Left(HoldKind.Sloper), Right(HoldKind.Sloper));
            yield return Case("feet on a smooth wall", FallReason.BadFeet, null, 0f, HoldKind.Smear, Left(HoldKind.Edge), Right(HoldKind.Edge));
            yield return Case("tired above a smooth wall", FallReason.Tired, FallReason.BadFeet, 0f, HoldKind.Smear, Left(HoldKind.Jug), Right(HoldKind.Jug));
            yield return Case("small edge in a big overhang", FallReason.WeakHolds, null, 30f, HoldKind.Foothold, Left(HoldKind.SmallEdge), Right(HoldKind.Jug));
        }

        [TestCaseSource(nameof(Reasons))]
        public void ReasonIsTheOneThatThePlayerSees(FallReason reason, FallReason? also, float overhang, HoldKind foot, HoldPlacement left, HoldPlacement right)
        {
            ClimberSimulation sim = InGame(Station(left, right, foot), overhang).Wait(0.5f);
            int steps = Until(ClimberPhase.Falling, sim, LiftRightHand, 30f);
            TestContext.WriteLine($"{steps * Dt:F1} s, {sim.Fall}");
            Assert.That(steps, Is.Not.EqualTo(Never));
            Assert.That(sim.Fall.Value.Limb, Is.EqualTo(Limb.LeftHand));
            Assert.That(sim.Fall.Value.Reason, Is.EqualTo(reason));
            Assert.That(sim.Fall.Value.Also, Is.EqualTo(also));
        }

        /// <summary>A jug holds one hand for more than four seconds above a smooth wall. Changing hands all the time it lasts two.</summary>
        [Test]
        public void ChangingHandsTooFastIsAReasonToo()
        {
            ClimberSimulation sim = InGame(Station(HoldKind.Jug, 0.25f, 1.5f, HoldKind.Smear)).Wait(1f);
            int steps = 0;
            for (int hand = 0; sim.Phase != ClimberPhase.Falling && steps < 500; hand = 1 - hand)
            {
                sim.Hold(new ClimberInput { Selected = (Limb)hand }, 15);
                steps += 15;
                do sim.Step(default, Dt);
                while (sim.State((Limb)hand) == LimbState.Placing && ++steps < 500);
            }
            TestContext.WriteLine($"{steps * Dt:F1} s, {sim.Fall}");
            Assert.That(steps, Is.LessThan(300));
            Assert.That(sim.Fall.Value.Also, Is.EqualTo(FallReason.TooFast));
        }

        /// <summary>
        /// The right hand lets go of an edge, the body sinks by two centimetres and hangs on a straight arm. The player answers after a moment.
        /// Without the give of the shoulder the hand stops one centimetre below its own hold and never takes it (found in plan 3.4).
        /// </summary>
        [TestCase(HoldKind.Edge, Limb.RightHand, 0.25f), TestCase(HoldKind.Edge, Limb.LeftHand, 0.25f), TestCase(HoldKind.Edge, Limb.RightHand, 0.45f)]
        [TestCase(HoldKind.Sloper, Limb.RightHand, 0.25f), TestCase(HoldKind.Sloper, Limb.LeftHand, 0.25f), TestCase(HoldKind.Sloper, Limb.RightHand, 0.45f)]
        [TestCase(HoldKind.SmallEdge, Limb.RightHand, 0.35f), TestCase(HoldKind.PinchNarrow, Limb.LeftHand, 0.35f)]
        public void SuddenMistakeCanBePutRight(HoldKind kind, Limb hand, float reaction)
        {
            List<HoldData> holds = Station(kind, 0.25f, 1.5f, HoldKind.Smear);
            ClimberSimulation sim = InGame(holds).Wait(1f);
            Vector3 hips = sim.Hips;
            sim.Hold(new ClimberInput { Selected = hand }, Mathf.RoundToInt(reaction / Dt));
            float missing = Vector3.Distance(holds[(int)hand].Position, sim.Hips + BodyModel.Root(hand)) - BodyModel.Reach(hand);
            float lowest = 0f, jump = 0f;
            Vector3 last = sim.Hips;
            int caught = Never;
            for (int i = 0; i < 200; i++)
            {
                sim.Step(default, Dt);
                if (caught == Never && sim.State(hand) == LimbState.Planted) caught = i;
                lowest = Mathf.Min(lowest, sim.Hips.y - hips.y);
                jump = Mathf.Max(jump, Vector3.Distance(sim.Hips, last));
                last = sim.Hips;
                Assert.That(sim.Damage(holds), Is.Null, $"step {i}");
            }
            TestContext.WriteLine($"{missing * 100f:F1} cm out of reach, caught after {caught * Dt:F2} s, {lowest * 100f:F1} cm lower, {jump * 1000f:F0} mm in a step");
            Assert.That(caught, Is.InRange(0, 10));
            Assert.That(sim.Phase, Is.EqualTo(ClimberPhase.Holding));
            Assert.That(sim.SlipCount, Is.Zero);
            Assert.That(lowest, Is.GreaterThan(-0.05f), "the body has hardly dropped");
            Assert.That(jump, Is.LessThan(0.005f), "and comes back without a jump");
            Assert.That(Vector3.Distance(sim.Hips, hips), Is.LessThan(0.05f));
            Assert.That(sim.Residual, Is.LessThan(sim.Tuning.residualTolerance));
        }

        /// <summary>The tired hand slips, but the other one is just coming back to its hold. Then the tired hand takes its own again.</summary>
        [Test]
        public void SlippedHandCanTakeAHoldAgain()
        {
            List<HoldData> holds = Station(HoldKind.Jug, 0.25f, 1.5f, HoldKind.Smear);
            ClimberSimulation sim = InGame(holds).Wait(1f);
            Assert.That(Until(ClimberPhase.Slipping, sim, LiftRightHand, 20f), Is.Not.EqualTo(Never));
            Assert.That(sim.LastSlip.Value.Limb, Is.EqualTo(Limb.LeftHand));
            Assert.That(Until(ClimberPhase.Holding, sim, default, 2f), Is.Not.EqualTo(Never), "the last chance");
            Assert.That(sim.State(Limb.RightHand), Is.EqualTo(LimbState.Planted));
            Assert.That(sim.State(Limb.LeftHand), Is.EqualTo(LimbState.Free));
            Assert.That(sim.MoveTo(holds, Limb.LeftHand, 0), Is.True);
            sim.Wait(5f);
            Assert.That(sim.Phase, Is.EqualTo(ClimberPhase.Holding));
            Assert.That(sim.SlipCount, Is.EqualTo(1));
            Assert.That(sim.GraceUsed, Is.Zero);
            Assert.That(sim.Damage(holds), Is.Null);
        }

        [Test]
        public void FallingBodyStaysWholeAndDoesWhatGravityTells()
        {
            List<HoldData> holds = new[] { (HoldKind.Edge, 9.5f), (HoldKind.Edge, 9.5f), (HoldKind.Smear, 8.1f), (HoldKind.Smear, 8.1f) }
                .Select((hold, i) => new HoldPlacement(hold.Item1, i % 2 == 0 ? -0.22f : 0.22f, hold.Item2).ToData()).ToList();
            ClimberSimulation sim = InGame(holds, tuning: new ClimberTuning { rope = false }).Wait(1f);
            Vector3[] last = null;
            Vector3 before = default;
            float speed = 0f, lost = 0f;
            for (int i = 0; lost < 0.5f; i++)
            {
                Assert.That(i, Is.LessThan(500), "this climber never falls");
                sim.Step(LiftRightHand, Dt);
                Vector3[] points = Points(sim.Pose);
                if (sim.Fall.HasValue)
                {
                    lost += Dt;
                    Assert.That(sim.Damage(holds), Is.Null, $"after {lost:F2} s");
                    Assert.That(sim.ActiveLimb, Is.Null, "nobody steers in the air");
                    // The way of the body, and a bit of swinging of the limbs.
                    float most = sim.Velocity.magnitude * Dt + 0.06f;
                    for (int k = 0; k < points.Length; k++) Assert.That(Vector3.Distance(points[k], last[k]), Is.LessThan(most), $"point {k} jumps after {lost:F2} s");
                }
                else
                {
                    before = sim.Hips;
                    speed = -sim.Velocity.y;
                }
                last = points;
            }
            Assert.That(before.y - sim.Hips.y, Is.EqualTo(speed * 0.5f + 0.5f * 9.81f * 0.25f).Within(0.08f));
        }

        [Test]
        public void FallWithoutARopeEndsOnTheGround()
        {
            foreach (float overhang in new[] { 0f, 30f })
            {
                ClimberSimulation sim = InGame(Station(HoldKind.SmallEdge, 0.25f, 1.5f, HoldKind.Smear), overhang, new ClimberTuning { rope = false });
                Assert.That(Until(ClimberPhase.Falling, sim, LiftRightHand, 5f), Is.Not.EqualTo(Never));
                sim.Hold(LiftRightHand, 200);
                Assert.That(Vector3.Dot(sim.Hips, sim.Up), Is.InRange(0.2f, 0.4f));
                Assert.That(sim.Velocity, Is.EqualTo(Vector3.zero));
                Assert.That(sim.GrabCount, Is.Zero);
            }
        }

        /// <summary>Whatever somebody presses, on good holds nobody falls while all four limbs hold on.</summary>
        [Test]
        public void NobodyFallsFromFourGoodHolds()
        {
            BoardLayout board = BoardLayouts.Get("P1");
            var problems = new string[4];
            var slips = new int[problems.Length];
            Parallel.For(0, problems.Length, seed =>
            {
                ClimberSimulation sim = Create(board, new ClimberTuning());
                var random = new System.Random(seed);
                var input = new ClimberInput();
                for (int i = 0; i < 3000; i++)
                {
                    if (sim.Phase == ClimberPhase.Falling) sim = Create(board, new ClimberTuning());
                    if (random.NextDouble() < 0.02) input.Selected = random.Next(6) is var limb && limb < 4 ? (Limb?)limb : null;
                    if (random.NextDouble() < 0.03) input.Move = Quaternion.Euler(0f, 0f, random.Next(360)) * Vector2.up;
                    bool all = Enumerable.Range(0, 4).All(limb => sim.State((Limb)limb) == LimbState.Planted);
                    sim.Step(input, Dt);
                    if (sim.Phase == ClimberPhase.Holding) continue;
                    slips[seed]++;
                    if (all) problems[seed] ??= $"step {i}: {sim.LastSlip} {sim.Fall}";
                }
            });
            TestContext.WriteLine($"{slips.Sum()} steps out of balance in 2 minutes");
            Assert.That(problems, Is.All.Null);
        }

        [Test]
        public void SameInputFallsInTheSameStep()
        {
            var wall = new BoardLayout("test", "", 0f, TrialWall.Layout.Holds, TrialWall.Layout.Moves.Where(move => move.RestSeconds == 0f).ToList(), width: TrialWall.Layout.Width);
            var reports = new VirtualPlayerReport[2];
            Parallel.For(0, 2, i => reports[i] = VirtualPlayer.Climb(wall, PlayerStyle.PeopleWithMistakes[5], new ClimberTuning()));
            Assert.That(reports[0].Fall.HasValue, Is.True, reports[0].ToString());
            Assert.That(reports[1].Seconds, Is.EqualTo(reports[0].Seconds));
            Assert.That(reports[1].ToString(), Is.EqualTo(reports[0].ToString()));
        }

        static Vector3[] Points(SkeletonPose pose) =>
            pose.Root.Concat(pose.Middle).Concat(pose.End).Concat(pose.Tip).Append(pose.Hips).Append(pose.Neck).Append(pose.HeadTop).ToArray();
    }
}
