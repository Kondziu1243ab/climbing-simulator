using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    public class ClimberSimulationTests
    {
        const float Dt = 0.01f;

        static ClimberSimulation Create(List<HoldData> holds, ClimberTuning tuning = null, float overhang = 0f, int[] start = null) =>
            new ClimberSimulation(holds, start ?? new[] { 0, 1, 2, 3 }, Quaternion.Euler(-overhang, 0f, 0f) * Vector3.up, tuning ?? new ClimberTuning());

        static List<HoldData> P1() => BoardLayouts.Get("P1").Data();

        static readonly Limb[] LadderOrder = { Limb.RightFoot, Limb.RightHand, Limb.LeftFoot, Limb.LeftHand };

        static bool MoveTo(ClimberSimulation sim, List<HoldData> holds, Limb limb, int target, Action check = null)
        {
            var climber = new AutoClimber(holds, new[] { new ClimbMove(limb, target) }, 0f, 0.5f, 3f);
            while (!climber.Done)
            {
                climber.Step(sim, Dt);
                check?.Invoke();
            }
            return climber.Report.Done == 1;
        }

        static void Wait(ClimberSimulation sim, float seconds, Action check = null)
        {
            for (float t = 0; t < seconds; t += Dt)
            {
                sim.Step(default, Dt);
                check?.Invoke();
            }
        }

        static void AssertBodyIsIntact(ClimberSimulation sim, List<HoldData> holds)
        {
            SkeletonPose pose = sim.Pose;
            Assert.That(float.IsNaN(sim.Hips.sqrMagnitude), Is.False);
            Assert.That(sim.Hips.z, Is.InRange(BodyModel.MinWallDistance - 0.01f, BodyModel.MaxWallDistance + 0.01f));
            for (int i = 0; i < 4; i++)
            {
                bool hand = i < 2;
                Assert.That(Vector3.Distance(pose.Root[i], pose.Middle[i]), Is.EqualTo(hand ? 0.28f : 0.42f).Within(0.003f), "upper bone");
                Assert.That(Vector3.Distance(pose.Middle[i], pose.End[i]), Is.EqualTo(hand ? 0.27f : 0.43f).Within(0.003f), "lower bone");
                Assert.That(Vector3.Distance(pose.End[i], pose.Tip[i]), Is.EqualTo(hand ? 0.10f : 0.09f).Within(0.003f), "hand or foot");
                if (sim.State((Limb)i) == LimbState.Planted)
                    Assert.That(Vector3.Distance(pose.Tip[i], holds[sim.HoldOf((Limb)i)].Position), Is.LessThan(0.001f), "grip slipped");
            }
        }

        [Test]
        public void P1_CanBeClimbedToTheTop()
        {
            const int rows = 5;
            var holds = P1();
            var sim = Create(holds);
            void Check() => AssertBodyIsIntact(sim, holds);
            for (int k = 1; k <= rows; k++)
                foreach (Limb limb in LadderOrder)
                {
                    Assert.That(MoveTo(sim, holds, limb, 4 * k + (int)limb, Check), Is.True, $"row {k}, {limb}");
                    Assert.That(Mathf.Abs(sim.Hips.x), Is.LessThan(0.2f), "hips must stay between the holds");
                }
            Assert.That(sim.Residual, Is.LessThan(sim.Tuning.residualTolerance));
        }

        [Test]
        public void P9_FarHoldNeedsHigherFeet()
        {
            var holds = BoardLayouts.Get("P9").Data();
            var low = Create(holds);
            Assert.That(MoveTo(low, holds, Limb.RightHand, 6), Is.False, "reached with low feet");
            Assert.That(low.HoldOf(Limb.RightHand), Is.EqualTo(1), "hand should return to its hold");
            Assert.That(low.State(Limb.RightHand), Is.EqualTo(LimbState.Planted));

            var high = Create(holds);
            Assert.That(MoveTo(high, holds, Limb.RightFoot, 5), Is.True);
            Assert.That(MoveTo(high, holds, Limb.LeftFoot, 4), Is.True);
            Assert.That(MoveTo(high, holds, Limb.RightHand, 6, () => AssertBodyIsIntact(high, holds)), Is.True, "did not reach with high feet");
        }

        [Test]
        public void ReleasedLimbWithoutHoldReturns()
        {
            var holds = P1();
            var sim = Create(holds);
            for (int i = 0; i < 20; i++) sim.Step(new ClimberInput { Selected = Limb.LeftHand, Move = Vector2.left }, Dt);
            Assert.That(sim.State(Limb.LeftHand), Is.EqualTo(LimbState.Moving));
            Wait(sim, 1f);
            Assert.That(sim.State(Limb.LeftHand), Is.EqualTo(LimbState.Planted));
            Assert.That(sim.HoldOf(Limb.LeftHand), Is.EqualTo(0));
        }

        [Test]
        public void SelectedHandReactsImmediately()
        {
            var sim = Create(P1());
            var input = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.right };
            Vector3 before = sim.Pose.Tip[1];
            for (int i = 0; i < 5; i++) sim.Step(input, Dt);
            Assert.That(sim.Pose.Tip[1].x - before.x, Is.GreaterThan(0.04f));
        }

        [TestCase(100), TestCase(101)]
        public void LiftingAFootDropsTheBodyAndItRecovers(int waitSteps)
        {
            var sim = Create(P1());
            for (int i = 0; i < waitSteps; i++) sim.Step(default, Dt);
            float start = sim.Hips.y, lowest = start;
            var input = new ClimberInput { Selected = Limb.RightFoot };
            for (int i = 0; i < 200; i++)
            {
                sim.Step(input, Dt);
                lowest = Mathf.Min(lowest, sim.Hips.y);
            }
            Assert.That(start - lowest, Is.InRange(0.02f, 0.055f), "weight must be visible");
            Assert.That(sim.Velocity.magnitude, Is.LessThan(0.05f), "body must settle");
        }

        [Test]
        public void HipStickMovesHipsOnlyWhenEnabled()
        {
            foreach (bool enabled in new[] { true, false })
            {
                var sim = Create(P1(), new ClimberTuning { hipStick = enabled });
                Wait(sim, 1f);
                float start = sim.Hips.x;
                for (int i = 0; i < 100; i++) sim.Step(new ClimberInput { Move = Vector2.right }, Dt);
                Assert.That(sim.Hips.x - start, enabled ? Is.GreaterThan(0.08f) : Is.LessThan(0.02f));
            }
        }

        [Test]
        public void RestingBodyIsStill()
        {
            var sim = Create(P1());
            Wait(sim, 2f);
            Vector3 min = sim.Hips, max = sim.Hips;
            Wait(sim, 2f, () => { min = Vector3.Min(min, sim.Hips); max = Vector3.Max(max, sim.Hips); });
            Assert.That((max - min).magnitude, Is.LessThan(0.01f));
        }

        /// <summary>The test against floating: forces on the holds must explain every acceleration of the body.</summary>
        [Test]
        public void HoldsCarryEveryMovementOfTheBody()
        {
            var holds = P1();
            var sim = Create(holds);
            Wait(sim, 1f);
            Vector3 velocity = sim.Velocity;
            float unexplained = 0f, moved = 0f, peakUse = 0f, restUse = 0f;
            int steps = 0;
            for (int i = 0; i < 4; i++) restUse = Mathf.Max(restUse, sim.Use((Limb)i));
            void Check()
            {
                Vector3 acceleration = (sim.Velocity - velocity) / Dt / 9.81f, forces = Vector3.zero;
                velocity = sim.Velocity;
                for (int i = 0; i < 4; i++)
                {
                    forces += sim.Force((Limb)i);
                    peakUse = Mathf.Max(peakUse, sim.Use((Limb)i));
                }
                unexplained += (acceleration + sim.Up - forces).sqrMagnitude;
                moved += acceleration.sqrMagnitude;
                steps++;
            }
            for (int k = 1; k <= 5; k++)
                foreach (Limb limb in LadderOrder) MoveTo(sim, holds, limb, 4 * k + (int)limb, Check);
            Assert.That(Mathf.Sqrt(moved / steps), Is.GreaterThan(0.05f), "the body must really move");
            Assert.That(Mathf.Sqrt(unexplained / steps), Is.LessThan(0.05f), "body weights that come from nowhere");
            Assert.That(peakUse, Is.GreaterThan(1.3f * restUse), "moving must cost more than standing");
        }

        /// <summary>As in Cairn: the limb goes first, the body follows only when the arm is not long enough.</summary>
        [Test]
        public void HandMovesFirstAndHipsFollowWhenItIsTooFar()
        {
            var sim = Create(P1());
            Wait(sim, 1f);
            Vector3 hips = sim.Hips, hand = sim.Pose.Tip[1];
            var input = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up };
            for (int i = 0; i < 20; i++) sim.Step(input, Dt);
            Assert.That((sim.Pose.Tip[1] - hand).magnitude, Is.GreaterThan(0.2f));
            Assert.That((sim.Hips - hips).magnitude, Is.LessThan(0.03f), "hips moved too early");
            for (int i = 0; i < 100; i++) sim.Step(input, Dt);
            // The climber already stands, so the hips have only the last centimetres left.
            Assert.That(sim.Hips.y - hips.y, Is.GreaterThan(0.05f), "hips did not follow");
            Assert.That(Vector3.Distance(sim.Pose.Tip[1], hips + BodyModel.Root(Limb.RightHand)), Is.GreaterThan(BodyModel.ArmReach + 0.03f));
        }

        [Test]
        public void StretchedHandGrabsTheHoldNextToItEvenWhenTheAimRunsAhead()
        {
            var up = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up };
            var holds = P1().GetRange(0, 4);
            // Where does a fully stretched hand with the aim ahead of it end? The hold goes right there.
            var scout = Create(holds);
            Wait(scout, 1f);
            for (int i = 0; i < 100; i++) scout.Step(up, Dt);
            Vector2 stretched = scout.Pose.Tip[1];
            holds.Add(new HoldPlacement(HoldKind.Jug, stretched.x, stretched.y - 0.03f).ToData());

            var sim = Create(holds);
            Wait(sim, 1f);
            for (int i = 0; i < 100; i++) sim.Step(up, Dt);
            Assert.That(Vector2.Distance(sim.Aim, holds[4].Position), Is.GreaterThan(1.5f * sim.Tuning.magnetRadius), "the aim must be ahead");
            Wait(sim, 0.5f);
            Assert.That(sim.HoldOf(Limb.RightHand), Is.EqualTo(4));
        }

        /// <summary>The way onto the first side holds of the main wall, one move right after another.</summary>
        [Test]
        public void BodyGetsReadyWhileALimbIsOnItsWayToAHold()
        {
            const int first = 52;
            BoardLayout wall = SpeedWall.Layout;
            var start = wall.Start.ToArray();
            foreach (ClimbMove move in wall.Moves.Take(first)) start[(int)move.Limb] = move.Hold;
            List<HoldData> holds = wall.Data();
            var sim = new ClimberSimulation(holds, start, wall.Up, new ClimberTuning());
            Wait(sim, 1f);
            var hasty = new AutoClimber(holds, wall.Moves.Skip(first).Take(8).ToList(), pace: 0f, settle: 0f, airTime: 0.8f);
            while (!hasty.Done) hasty.Step(sim, Dt);
            Assert.That(hasty.Report.Done, Is.EqualTo(8));
            Assert.That(hasty.Report.GraceUsed, Is.LessThan(0.3f));
        }

        [Test]
        public void BodyComesToTheHoldEvenWhenTheStickIsLetGoNearIt()
        {
            var holds = P1().GetRange(0, 4);
            var scout = Create(holds);
            Wait(scout, 1f);
            Vector3 shoulder = scout.Pose.Root[1];
            float inWall = Mathf.Sqrt(BodyModel.ArmReach * BodyModel.ArmReach - shoulder.z * shoulder.z);
            holds.Add(new HoldPlacement(HoldKind.Jug, shoulder.x + inWall + 0.06f, shoulder.y).ToData());

            var sim = Create(holds);
            Wait(sim, 1f);
            // A gentle player lets go of the stick as soon as the magnet has the hold, and keeps the button.
            for (int i = 0; i < 100 && sim.OutOfReach != 4; i++)
                sim.Step(new ClimberInput { Selected = Limb.RightHand, Move = ((Vector2)(holds[4].Position - sim.Pose.Tip[1])).normalized }, Dt);
            Assert.That(sim.OutOfReach, Is.EqualTo(4), "the hold must be too far at first");
            int offered = 0;
            for (int i = 0; i < 150; i++)
            {
                sim.Step(new ClimberInput { Selected = Limb.RightHand }, Dt);
                if (sim.Candidate == 4) offered++;
            }
            Assert.That(offered, Is.GreaterThan(90), "the body must come to the hold and stay there");
        }

        static float Bend(ClimberSimulation sim, Limb limb)
        {
            int i = (int)limb;
            return Vector3.Angle(sim.Pose.Root[i] - sim.Pose.Middle[i], sim.Pose.End[i] - sim.Pose.Middle[i]);
        }

        /// <summary>The same on the left and on the right, so the body has no reason to lean to a side (puzzles 1 and 6).</summary>
        [TestCase(HoldKind.Jug, 1.1f, HoldKind.Foothold), TestCase(HoldKind.Jug, 1.5f, HoldKind.Foothold)]
        [TestCase(HoldKind.SmallEdge, 1.1f, HoldKind.Foothold), TestCase(HoldKind.SmallEdge, 1.4f, HoldKind.Foothold)]
        [TestCase(HoldKind.Jug, 1.5f, HoldKind.Smear)]
        public void BodyRestsInTheMiddleOfSymmetricHolds(HoldKind hand, float height, HoldKind foot)
        {
            var sim = Create(Station(hand, 0.2f, height, foot));
            Wait(sim, 3f);
            Assert.That(sim.Hips.x, Is.EqualTo(0f).Within(0.03f));
            Assert.That(Bend(sim, Limb.LeftFoot), Is.EqualTo(Bend(sim, Limb.RightFoot)).Within(5f), "knees");
        }

        /// <summary>The owner asked why the other leg is not straight. On good holds nothing makes the body crouch.</summary>
        [TestCase(1.1f), TestCase(1.3f), TestCase(1.5f)]
        public void ClimberStandsOnStraightLegsUnderGoodHolds(float height)
        {
            var sim = Create(Station(HoldKind.Jug, 0.2f, height, HoldKind.Foothold));
            Wait(sim, 3f);
            Assert.That(Mathf.Min(Bend(sim, Limb.LeftFoot), Bend(sim, Limb.RightFoot)), Is.GreaterThan(140f));
        }

        static List<HoldData> Station(HoldKind hand, float x, float height, HoldKind foot) => new List<HoldData>
        {
            new HoldPlacement(hand, -x, height).ToData(), new HoldPlacement(hand, x, height).ToData(),
            new HoldPlacement(foot, -x, 0.1f).ToData(), new HoldPlacement(foot, x, 0.1f).ToData()
        };

        /// <summary>Puzzle 1: the foot used to pass 17 cm from the hip, where no leg can fold, and the knee made a wild swing.</summary>
        [Test]
        public void LiftedFootGoesAroundTheHip()
        {
            var sim = Create(Station(HoldKind.SmallEdge, 0.18f, 1.1f, HoldKind.Foothold));
            Wait(sim, 2f);
            Vector3 knee = sim.Pose.Middle[2], foot = sim.Pose.Tip[2];
            for (int i = 0; i < 100; i++)
            {
                sim.Step(new ClimberInput { Selected = Limb.LeftFoot, Move = i < 30 ? Vector2.up : Vector2.zero }, Dt);
                if (i >= 10) Assert.That(Vector3.Distance(sim.Pose.Tip[2], sim.Pose.Root[2]), Is.GreaterThan(BodyModel.LegFold - 0.05f), $"step {i}");
                float carried = Vector3.Distance(sim.Pose.Tip[2], foot);
                Assert.That(Vector3.Distance(sim.Pose.Middle[2], knee) - carried, Is.LessThan(0.035f), $"knee in step {i}");
                knee = sim.Pose.Middle[2];
                foot = sim.Pose.Tip[2];
            }
        }

        [Test]
        public void JointsStayWithinTheirLimits()
        {
            var holds = P1();
            var sim = Create(holds);
            void Check()
            {
                for (int i = 0; i < 4; i++)
                {
                    float angle = Vector3.Angle(sim.Pose.Root[i] - sim.Pose.Middle[i], sim.Pose.End[i] - sim.Pose.Middle[i]);
                    Assert.That(angle, Is.GreaterThan((i < 2 ? BodyModel.MinElbowAngle : BodyModel.MinKneeAngle) - 1f), $"{(Limb)i} bends too far");
                    Assert.That(sim.Pose.Middle[i].z, Is.GreaterThan(BodyModel.JointClearance - 0.01f), $"{(Limb)i} is inside the wall");
                }
            }
            for (int k = 1; k <= 5; k++)
                foreach (Limb limb in LadderOrder) MoveTo(sim, holds, limb, 4 * k + (int)limb, Check);
        }

        [Test]
        public void OverhangCanBeClimbedAndHeldStill()
        {
            var holds = P1();
            var sim = Create(holds, null, 30f);
            Assert.That(sim.Up.z, Is.EqualTo(-0.5f).Within(0.001f), "gravity must pull away from the wall");
            for (int k = 1; k <= 2; k++)
                foreach (Limb limb in LadderOrder)
                    Assert.That(MoveTo(sim, holds, limb, 4 * k + (int)limb), Is.True, $"row {k}, {limb}");
            var lifted = new ClimberInput { Selected = Limb.RightFoot };
            for (int i = 0; i < 200; i++) sim.Step(lifted, Dt);
            Vector3 hips = sim.Hips;
            for (int i = 0; i < 100; i++)
            {
                sim.Step(lifted, Dt);
                Assert.That((sim.Hips - hips).magnitude, Is.LessThan(0.02f), "body must not shake on three good holds");
            }
        }

        /// <summary>Turned holds make the arms work in unusual directions, and the climber goes sideways.</summary>
        [Test]
        public void TraverseKeepsTheBodyIntact()
        {
            BoardLayout board = BoardLayouts.Get("P4");
            List<HoldData> holds = board.Data();
            var sim = Create(holds, null, board.Overhang);
            Assert.That(sim.Hips.x, Is.EqualTo(-2f).Within(0.1f), "the climber must start between the first holds");
            var climber = new AutoClimber(holds, board.Moves);
            while (!climber.Done)
            {
                climber.Step(sim, Dt);
                AssertBodyIsIntact(sim, holds);
                for (int i = 0; i < 2; i++)
                    Assert.That(DistanceToSegment(sim.Pose.Middle[i], sim.Pose.Hips, sim.Pose.Neck), Is.GreaterThan(0.13f), "elbow inside the torso");
                Assert.That(sim.Pose.Tip[0].x, Is.LessThan(sim.Pose.Tip[1].x), "hands crossed");
            }
            Assert.That(sim.Hips.x, Is.EqualTo(2f).Within(0.4f));
            // The last holds are upside down. The hips have to leave the low position for the better one half a metre higher.
            for (int i = 0; i < 200; i++) sim.Step(default, Dt);
            Assert.That(sim.Hips.y, Is.GreaterThan(0.8f));
        }

        /// <summary>
        /// Puzzle 1: an elbow used to jump by half a metre in one step, whenever two places for it were almost equally good.
        /// A slow throw to the other side is as bad, unless the hand itself moves that far.
        /// </summary>
        [TestCase("P1"), TestCase("P4"), TestCase("P6k"), TestCase("P9"), TestCase("SpeedWall")]
        public void ElbowsAndKneesDoNotJump(string name)
        {
            BoardLayout board = name == "SpeedWall" ? SpeedWall.Layout : BoardLayouts.Get(name);
            List<HoldData> holds = board.Data();
            var sim = new ClimberSimulation(holds, board.Start, board.Up, new ClimberTuning());
            var climber = new AutoClimber(holds, board.Moves, pace: 0.6f);
            var last = new SkeletonPose();
            last.CopyFrom(sim.Pose);
            const int window = 25;
            var elbows = new Vector3[2, window];
            var hands = new Vector3[2, window];
            var quiet = new int[2];
            int throws = 0, step = 0;
            for (float time = 0f; !climber.Done && time < 60f; time += Dt)
            {
                climber.Step(sim, Dt);
                SkeletonPose pose = sim.Pose;
                for (int i = 0; i < 4; i++)
                {
                    // What is left when the movement of the shoulder and of the hand is taken away.
                    float carried = Mathf.Max(Vector3.Distance(pose.Root[i], last.Root[i]), Vector3.Distance(pose.Tip[i], last.Tip[i]));
                    Assert.That(Vector3.Distance(pose.Middle[i], last.Middle[i]) - carried, Is.LessThan(0.05f), $"{(Limb)i} at {time:F2} s");
                }
                for (int i = 0; i < 2; i++)
                {
                    Vector3 elbow = pose.Middle[i] - pose.Root[i], hand = pose.Tip[i] - pose.Root[i];
                    int slot = step % window;
                    if (step >= window && --quiet[i] < 0
                        && Vector3.Distance(elbow, elbows[i, slot]) - Vector3.Distance(hand, hands[i, slot]) > 0.18f)
                    {
                        throws++;
                        quiet[i] = window;
                    }
                    elbows[i, slot] = elbow;
                    hands[i, slot] = hand;
                }
                step++;
                last.CopyFrom(pose);
            }
            TestContext.WriteLine($"throws of an elbow: {throws}");
            Assert.That(throws, Is.LessThanOrEqualTo(3));
        }

        static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b) =>
            Vector3.Distance(point, a + (b - a) * Mathf.Clamp01(Vector3.Dot(point - a, b - a) / (b - a).sqrMagnitude));

        [TestCase("P1", 0b1111), TestCase("P1", 0b0101), TestCase("P1", 0b0011), TestCase("P1", 0b0110), TestCase("P10", 0b0101)]
        public void RandomInputNeverBreaksTheBody(string name, int held)
        {
            BoardLayout board = BoardLayouts.Get(name);
            List<HoldData> holds = board.Data();
            var start = new int[4];
            for (int i = 0; i < 4; i++) start[i] = (held & (1 << i)) != 0 ? board.Start[i] : -1;
            for (int seed = 0; seed < 5; seed++)
            {
                var random = new System.Random(seed);
                var sim = Create(holds, null, board.Overhang, start);
                var input = new ClimberInput();
                for (int i = 0; i < 600; i++)
                {
                    if (random.NextDouble() < 0.05)
                    {
                        int limb = random.Next(6);
                        input.Selected = limb < 4 ? (Limb?)limb : null;
                    }
                    if (random.NextDouble() < 0.05)
                        input.Move = Quaternion.Euler(0f, 0f, random.Next(360)) * Vector2.up;
                    sim.Step(input, Dt);
                    AssertBodyIsIntact(sim, holds);
                }
                Wait(sim, 2f);
                for (int i = 0; i < 4; i++)
                    Assert.That(sim.State((Limb)i), Is.EqualTo(sim.HoldOf((Limb)i) < 0 ? LimbState.Free : LimbState.Planted), $"seed {seed}: {(Limb)i} is stuck");
            }
        }
    }
}
