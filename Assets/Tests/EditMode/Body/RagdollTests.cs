using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using ClimbingSim.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The falling body in a scene of its own with a wall and a ground. The poses at the start come from the simulation, as in the game.</summary>
    [Category(Group.Body)]
    public class RagdollTests
    {
        const float Dt = TestClimb.Dt, High = 3f;
        Scene scene;
        PhysicsScene physics;
        ClimberRagdoll ragdoll;
        Board board;
        readonly SkeletonPose before = new SkeletonPose(), start = new SkeletonPose(), pose = new SkeletonPose();

        [SetUp]
        public void SetUp()
        {
            scene = EditorSceneManager.NewPreviewScene();
            physics = scene.GetPhysicsScene();
            ragdoll = new ClimberRagdoll(scene);
            Solid(null, new Vector3(0f, -0.05f, 0f), new Vector3(24f, 0.1f, 24f));
            board = new GameObject("Board").AddComponent<Board>();
            SceneManager.MoveGameObjectToScene(board.gameObject, scene);
            Solid(board.transform, new Vector3(0f, 3f, 0.1f), new Vector3(4f, 14f, 0.2f));
        }

        [TearDown]
        public void TearDown()
        {
            ragdoll.Destroy();
            EditorSceneManager.ClosePreviewScene(scene);
        }

        void Solid(Transform parent, Vector3 position, Vector3 size)
        {
            var box = new GameObject("Solid").AddComponent<BoxCollider>();
            SceneManager.MoveGameObjectToScene(box.gameObject, scene);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.size = size;
        }

        /// <summary>Takes the last two poses of a climb and lets go.</summary>
        void LetGo(ClimberSimulation sim, float overhang, Action step)
        {
            board.transform.SetPositionAndRotation(new Vector3(0f, High, 0f), Quaternion.Euler(-overhang, 0f, 0f));
            before.CopyFrom(sim.Pose);
            step();
            start.CopyFrom(sim.Pose);
            ragdoll.Begin(board, before, start, Dt);
        }

        void LetGo(string name, ClimberInput input = default)
        {
            BoardLayout layout = BoardLayouts.Get(name);
            ClimberSimulation sim = TestClimb.Create(layout).Wait(0.5f);
            LetGo(sim, layout.Overhang, () => sim.Step(input, Dt));
        }

        void Fall(float seconds, Action check = null)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++)
            {
                physics.Simulate(Dt);
                ragdoll.Step(board, pose, Dt);
                check?.Invoke();
            }
        }

        static Vector3[] Points(SkeletonPose pose) =>
            pose.Root.Concat(pose.Middle).Concat(pose.End).Concat(pose.Tip).Concat(new[] { pose.Hips, pose.WaistPoint, pose.RibsPoint, pose.Neck, pose.HeadTop }).ToArray();

        static float Stretch(SkeletonPose pose)
        {
            float worst = Mathf.Abs(Vector3.Distance(pose.Neck, pose.HeadTop) - BodyModel.Head);
            for (int i = 0; i < 4; i++)
                worst = Mathf.Max(worst, Mathf.Abs(Vector3.Distance(pose.Root[i], pose.Middle[i]) - (i < 2 ? BodyModel.UpperArm : BodyModel.Thigh)),
                    Mathf.Abs(Vector3.Distance(pose.Middle[i], pose.End[i]) - (i < 2 ? BodyModel.Forearm : BodyModel.Shank)));
            return worst;
        }

        /// <summary>How straight an elbow or a knee is: 180 is a straight limb.</summary>
        static float Angle(SkeletonPose pose, int limb) => Vector3.Angle(pose.Root[limb] - pose.Middle[limb], pose.End[limb] - pose.Middle[limb]);

        static IEnumerable<int> Falls => Enumerable.Range(0, 50);

        /// <summary>50 random climbs on all boards, every fifth at 45 degrees, stopped in the middle of a move.</summary>
        [TestCaseSource(nameof(Falls))]
        public void BodyFallsInOnePiece(int number)
        {
            var random = new System.Random(number);
            BoardLayout layout = BoardLayouts.All[number % BoardLayouts.All.Count];
            ClimberSimulation sim = TestClimb.Create(layout);
            var input = new ClimberInput();
            void Play()
            {
                int choice = random.Next(200);
                if (choice < 6) input.Selected = choice < 4 ? (Limb?)choice : null;
                if (random.NextDouble() < 0.03) input.Move = Quaternion.Euler(0f, 0f, random.Next(360)) * Vector2.up;
                sim.Step(input, Dt);
            }
            for (int i = random.Next(50, 250); i > 0; i--) Play();
            LetGo(sim, number % 5 == 4 ? 45f : layout.Overhang, Play);

            Vector3[] old = Points(before), last = Points(start);
            int steps = 0;
            Fall(1.6f, () =>
            {
                Vector3[] now = Points(pose);
                for (int i = 0; i < now.Length; i++)
                {
                    Assert.That(float.IsNaN(now[i].x) || float.IsNaN(now[i].y) || float.IsNaN(now[i].z), Is.False, $"step {steps}");
                    if (steps == 0)
                        Assert.That(Vector3.Distance(now[i], last[i]), Is.LessThan(Vector3.Distance(last[i], old[i]) + 0.01f), $"point {i} jumps in the first step");
                    Assert.That(now[i].z, Is.GreaterThan(-0.01f), $"step {steps}: point {i} is in the wall");
                    // A foot that lands at 7 m/s sinks in for a step, but less than it is thick.
                    Assert.That(board.ToWorld(now[i]).y, Is.GreaterThan(-0.03f), $"step {steps}: point {i} is in the ground");
                }
                // A hard landing pulls the joints a little, in the air they hold. In the first 0.3 s the limbs that gave on the wall get their length back.
                Assert.That(Stretch(pose), Is.LessThan(0.03f), $"step {steps}: a joint comes apart");
                for (int i = 0; i < 4; i++)
                    Assert.That(Angle(pose, i), Is.GreaterThan(i < 2 ? 12f : 8f), $"step {steps}: limb {i} is folded into itself");
                steps++;
            });
        }

        [Test]
        public void BodyKeepsTheSpeedItHad()
        {
            // The start of a jump is fast: 2-3 m/s up. A short jump lets go in the air with the same speed.
            BoardLayout layout = BoardLayouts.Get("P12");
            ClimberSimulation sim = TestClimb.Create(layout).Wait(0.5f);
            var jump = new ClimberInput { Jump = true, Move = Vector2.up };
            sim.Hold(jump, 60);
            for (int i = 0; i < 100 && sim.JumpPhase != JumpPhase.Flight; i++) sim.Step(default, Dt);
            Assume.That(sim.JumpPhase, Is.EqualTo(JumpPhase.Flight));
            LetGo(sim, layout.Overhang, () => sim.Step(default, Dt));
            Vector3 speed = (start.Hips - before.Hips) / Dt;
            Assume.That(speed.y, Is.GreaterThan(1.5f));
            Fall(0.1f);
            // The whole body slows down by gravity and by nothing else.
            float rise = pose.CenterOfMass.y - CenterOfParts(start).y;
            float expected = CenterOfParts(start).y - CenterOfParts(before).y;
            expected = expected / Dt * 0.1f - 0.5f * 9.81f * 0.01f;
            Assert.That(rise, Is.EqualTo(expected).Within(0.03f));
        }

        /// <summary>Centre of the pose, counted as the ragdoll counts it.</summary>
        Vector3 CenterOfParts(SkeletonPose from)
        {
            var other = new ClimberRagdoll(scene);
            var result = new SkeletonPose();
            other.Begin(board, from, from, Dt);
            other.Step(board, result, Dt);
            other.Destroy();
            return result.CenterOfMass;
        }

        [Test]
        public void NothingHoldsTheBodyInTheAir()
        {
            LetGo("P6");
            float from = CenterOfParts(start).y;
            Vector3 wall = CenterOfParts(start);
            Fall(0.4f);
            // At 45 degrees the wall leans away from the way down, so the body falls free.
            float down = Vector3.Dot(wall - pose.CenterOfMass, board.Up);
            Assert.That(down, Is.EqualTo(0.5f * 9.81f * 0.16f).Within(0.05f));
            Assert.That(from, Is.GreaterThan(0f));
        }

        /// <summary>Stiff legs would stand on the ground like a statue: the muscles alone keep the knees at about 105 degrees.</summary>
        [Test]
        public void LegsGiveWayWhenTheBodyLands()
        {
            LetGo("P1");
            float least = 180f;
            Fall(1.5f, () => least = Mathf.Min(least, Angle(pose, 2), Angle(pose, 3)));
            Assert.That(least, Is.LessThan(60f));
        }

        /// <summary>The rope catches the body in the middle of any move and any speed. At the end of the fall it hangs with the head up where the simulation wants it.</summary>
        [Test]
        public void RopeCatchesTheBody([Values("P1", "P2", "P3", "P4", "P6")] string name, [Values(1f, 2f)] float drop, [Values(0f, 3f)] float speed)
        {
            LetGo(name);
            // As after a jump that was too short.
            for (int i = 0; i < before.Tip.Length; i++)
            {
                before.Root[i] -= Vector3.up * (speed * Dt);
                before.Middle[i] -= Vector3.up * (speed * Dt);
                before.End[i] -= Vector3.up * (speed * Dt);
                before.Tip[i] -= Vector3.up * (speed * Dt);
            }
            before.Hips -= Vector3.up * (speed * Dt);
            before.Neck -= Vector3.up * (speed * Dt);
            before.HeadTop -= Vector3.up * (speed * Dt);
            ragdoll.Stop();
            ragdoll.Begin(board, before, start, Dt);

            Vector3 top = board.ToWorld(ClimberRope.Top(start.Hips, board.Up, start.Hips.y + 6f));
            const float lowest = 0.65f;
            float stop = board.ToWorld(start.Hips).y - drop, length = ClimberRagdoll.RopeLength(top, board.ToWorld(start.Hips), drop, lowest), hardest = 0f, stretch = 0f, inWall = 0f;
            Vector3 old = start.Hips;
            float last = 0f;
            void Check()
            {
                hardest = Mathf.Max(hardest, ragdoll.HangOn(top, length));
                stretch = Mathf.Max(stretch, Stretch(pose));
                foreach (Vector3 point in Points(pose)) inWall = Mathf.Min(inWall, point.z);
                last = Vector3.Distance(old, pose.Hips) / Dt;
                old = pose.Hips;
            }
            Fall(2f, Check);
            float height = board.ToWorld(pose.Hips).y, upright = Vector3.Dot((pose.Neck - pose.Hips).normalized, board.Up);
            TestContext.WriteLine($"pull {hardest:F1} BW, hangs {height - stop:F2} m from the stop at {last:F2} m/s, upright {upright:F2}, joints {stretch * 100f:F1} cm, wall {inWall * 100f:F1} cm");
            Assert.That(hardest, Is.InRange(1.2f, 4f));
            if (BoardLayouts.Get(name).Overhang > 5f) Assert.That(height, Is.InRange(lowest - 0.2f, stop + 0.2f), "swings out from under the overhang");
            else
            {
                Assert.That(height, Is.EqualTo(stop).Within(0.2f));
                Assert.That(last, Is.LessThan(0.8f), "still flying about");
            }
            Assert.That(upright, Is.GreaterThan(0.6f));
            Assert.That(stretch, Is.LessThan(0.03f));
            Assert.That(inWall, Is.GreaterThan(-0.01f));
        }

        [Test]
        public void SecondFallIsLikeTheFirst()
        {
            LetGo("P1");
            Fall(0.5f);
            Vector3[] first = Points(pose);
            Fall(1f);
            ragdoll.Stop();
            Assert.That(ragdoll.Active, Is.False);
            for (int i = 0; i < 20; i++) physics.Simulate(Dt);
            ragdoll.Begin(board, before, start, Dt);
            Fall(0.5f);
            Vector3[] second = Points(pose);
            for (int i = 0; i < first.Length; i++) Assert.That(Vector3.Distance(first[i], second[i]), Is.LessThan(0.02f), $"point {i}");
        }

        [Test]
        public void RagdollCostsLessThanAMillisecond()
        {
            LetGo("P1");
            Fall(0.2f);
            var watch = Stopwatch.StartNew();
            Fall(1.5f);
            Assert.That(watch.Elapsed.TotalMilliseconds / 150f, Is.LessThan(1f));
        }

        /// <summary>A loose limb hangs up to 14 cm off its hold, but only in the picture. The first picture of a fall must still show it there.</summary>
        [Test]
        public void MovementsOfThePictureFadeOut()
        {
            LetGo("P1");
            var drawn = new SkeletonPose();
            drawn.CopyFrom(start);
            drawn.ShiftTip(Limb.LeftHand, FeedbackMotion.HandOff);
            var fade = new FadeOut();
            fade.Remember(start, drawn);
            Vector3[] last = Points(drawn);
            float most = 0f;
            for (int frame = 0; frame < 40; frame++)
            {
                pose.CopyFrom(start);
                fade.Apply(pose, Dt);
                Vector3[] now = Points(pose);
                most = Mathf.Max(most, now.Zip(last, Vector3.Distance).Max());
                last = now;
            }
            Assert.That(most, Is.LessThan(0.01f), "the picture jumps");
            Assert.That(last.Zip(Points(start), Vector3.Distance).Max(), Is.LessThan(1e-4f), "after a moment it is the falling body and nothing else");
        }
    }
}
