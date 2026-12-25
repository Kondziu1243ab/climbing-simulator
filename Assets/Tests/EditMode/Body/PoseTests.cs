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

        /// <summary>Forwards a thigh goes past the belly, to the side a little below level, and backwards hardly at all.</summary>
        [Test]
        public void HipHasTheRangeOfAHuman()
        {
            static float Over(float around, float lifted) => BodyModel.OverHipRange(
                Quaternion.Euler(0f, -around, 0f) * Quaternion.Euler(lifted, 0f, 0f) * Vector3.down, 1f);
            Assert.That(Over(0f, 0f), Is.Zero);
            Assert.That(Over(0f, 120f), Is.Zero, "a high step");
            Assert.That(Over(45f, 110f), Is.Zero, "a frog");
            Assert.That(Over(90f, 70f), Is.Zero);
            Assert.That(Over(90f, 100f), Is.EqualTo(25f).Within(0.5f));
            Assert.That(Over(135f, 50f), Is.EqualTo(20f).Within(0.5f), "out and behind the back");
            Assert.That(Over(180f, 60f), Is.EqualTo(43f).Within(0.5f), "behind the back");
            Assert.That(Over(-45f, 80f), Is.EqualTo(30f).Within(0.5f), "across the other leg");
        }

        /// <summary>The side on which a knee stands is only a look. Swinging it moved the centre of mass, and hard holds let go.</summary>
        [Test]
        public void KneeDoesNotMoveTheWeight()
        {
            Vector3 hips = new Vector3(0f, 1f, 0.3f);
            Vector3[] Tips(float feet) => new[] { new Vector3(-0.25f, 1.6f, 0.05f), new Vector3(0.25f, 1.6f, 0.05f), new Vector3(-0.12f, feet, 0.05f), new Vector3(0.12f, feet, 0.05f) };
            SkeletonPose fresh = new SkeletonPose(), moved = new SkeletonPose();
            fresh.Build(hips, Quaternion.identity, Quaternion.identity, Tips(0.8f));
            moved.Build(hips, Quaternion.identity, Quaternion.identity, Tips(1.25f));
            moved.Build(hips, Quaternion.identity, Quaternion.identity, Tips(0.8f), dt: 0.01f);
            Assert.That(Vector3.Distance(fresh.Middle[2], moved.Middle[2]), Is.GreaterThan(0.05f), "the knees have to stand elsewhere");
            Assert.That(Vector3.Distance(fresh.CenterOfMass, moved.CenterOfMass), Is.LessThan(1e-3f));
        }

        /// <summary>The pelvis makes room for the knees, but only in the picture: the shoulders and the weight stay where the forces have put them.</summary>
        [Test]
        public void CrouchSitsBackWithoutMovingTheWeight()
        {
            static SkeletonPose Crouch(float fromWall)
            {
                var pose = new SkeletonPose();
                Vector3[] tips = { new Vector3(-0.25f, 1.6f, 0.05f), new Vector3(0.25f, 1.6f, 0.05f), new Vector3(-0.12f, 0.85f, 0.05f), new Vector3(0.12f, 0.85f, 0.05f) };
                pose.Build(new Vector3(0f, 1f, fromWall), Quaternion.identity, Quaternion.identity, tips);
                return pose;
            }
            SkeletonPose near = Crouch(0.25f), far = Crouch(0.4f);
            Assert.That(near.Hips.z, Is.EqualTo(0.38f).Within(0.02f));
            Assert.That(near.Neck, Is.EqualTo(new Vector3(0f, 1f + BodyModel.Torso, 0.25f)));
            Assert.That(Vector3.Distance(near.Hips, near.Neck), Is.EqualTo(BodyModel.Torso).Within(1e-3f), "the spine does not get longer");
            Assert.That(far.Hips.z, Is.EqualTo(0.4f).Within(1e-3f), "enough room already");
            // Four fifths of the body move with the hips. With the weight of the pelvis that sat back it would be only 7 cm of these 15.
            float moved = far.CenterOfMass.z - near.CenterOfMass.z;
            TestContext.WriteLine($"weight {moved:F3}");
            Assert.That(moved, Is.GreaterThan(0.085f));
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
