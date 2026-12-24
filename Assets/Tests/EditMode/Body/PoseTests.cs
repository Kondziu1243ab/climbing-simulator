using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Elbows, knees and bones: the body stays whole, whatever the player does.</summary>
    [Category(Group.Body)]
    public class PoseTests
    {
        /// <summary>The first look after every change. All boards and tempos are in BoardTests.</summary>
        [Test]
        public void P1_CanBeClimbedToTheTop()
        {
            Ascent climb = Ascents.Get("P1", Tempo.Calm);
            Assert.That(climb.Report.ReachedTop, Is.True, climb.ToString());
            Assert.That(climb.Damage, Is.Null);
            Assert.That(climb.BadJoint, Is.Null);
            Assert.That(climb.Sideways, Is.LessThan(0.2f), "hips must stay between the holds");
            Assert.That(climb.Report.GraceUsed, Is.Zero);
        }

        /// <summary>Puzzle 1: the foot used to pass 17 cm from the hip, where no leg can fold, and the knee made a wild swing.</summary>
        [Test]
        public void LiftedFootGoesAroundTheHip()
        {
            ClimberSimulation sim = Create(Station(HoldKind.SmallEdge, 0.18f, 1.1f, HoldKind.Foothold)).Wait(2f);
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

        /// <summary>The wrist and the heel used to straighten in ten steps, and every step threw the elbow by centimetres.</summary>
        [Test]
        public void JointMovesSmoothlyWhenTheLimbStraightens()
        {
            var pose = new SkeletonPose();
            var hips = new Vector3(0f, 1f, 0.25f);
            var last = new Vector3[4];
            for (int step = 0; step <= 400; step++)
            {
                // From bent to straight, 1 mm at a time.
                float part = Mathf.Lerp(0.75f, 1f, step / 400f);
                var tips = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    Vector3 way = new Vector3(((Limb)i).Side() * 0.2f, i < 2 ? 1f : -1f, -0.15f).normalized;
                    tips[i] = hips + BodyModel.Root((Limb)i) + way * (BodyModel.Reach((Limb)i) * part);
                }
                pose.Build(hips, Quaternion.identity, Quaternion.identity, tips);
                for (int i = 0; i < 4; i++)
                {
                    if (step > 0) Assert.That(Vector3.Distance(pose.Middle[i], last[i]), Is.LessThan(0.012f), $"{(Limb)i} at {part:F3} of its reach");
                    last[i] = pose.Middle[i];
                }
            }
        }

        [TestCase("P1", 0b1111), TestCase("P1", 0b0101), TestCase("P1", 0b0011), TestCase("P1", 0b0110), TestCase("P10", 0b0101)]
        public void RandomInputNeverBreaksTheBody(string name, int held)
        {
            BoardLayout board = BoardLayouts.Get(name);
            List<HoldData> holds = board.Data();
            var start = new int[4];
            for (int i = 0; i < 4; i++) start[i] = (held & (1 << i)) != 0 ? board.Start[i] : -1;
            var problems = new string[5];
            Parallel.For(0, problems.Length, seed =>
            {
                var random = new System.Random(seed);
                var sim = Create(holds, board.Overhang, start, new ClimberTuning());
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
                    problems[seed] ??= sim.Damage(holds);
                }
                sim.Wait(2f);
                for (int i = 0; i < 4; i++)
                    if (sim.State((Limb)i) != (sim.HoldOf((Limb)i) < 0 ? LimbState.Free : LimbState.Planted)) problems[seed] ??= $"{(Limb)i} is stuck";
            });
            Assert.That(problems, Is.All.Null);
        }
    }
}
