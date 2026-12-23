using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Cases A-M and their results from docs/analiza/modele/effort_solver.py.</summary>
    [Category(Group.Solver)]
    public class EffortSolverTests
    {
        struct Hold { public Vector3 G; public float Mu, Cap; }

        static readonly Hold Jug = new Hold { G = new Vector3(0, 1, -0.5f), Mu = 0.9f, Cap = 1f };
        static readonly Hold Crimp = new Hold { G = new Vector3(0, 1, -0.2f), Mu = 0.45f, Cap = 0.45f };
        static readonly Hold Foothold = new Hold { G = new Vector3(0, 1, 0.5f), Mu = 0.8f, Cap = 1.5f };
        static readonly Hold Smear = new Hold { G = new Vector3(0, 0, 1), Mu = 0.7f, Cap = 0.8f };
        static readonly Vector3[] Positions =
            { new Vector3(-0.25f, 1.7f, 0), new Vector3(0.25f, 1.7f, 0), new Vector3(-0.2f, 0, 0), new Vector3(0.2f, 0, 0) };

        // limbs, hand hold, foot hold, com, overhang, loads, residual, wobble
        static IEnumerable<TestCaseData> Cases()
        {
            var com = new Vector3(0, 1, 0.25f);
            yield return Case("A", "LH RH LF RF", com, 0, new[] { .171f, .171f, .354f, .354f }, 0f, 0f);
            yield return Case("B", "LH RH LF RF", new Vector3(0, 1, 0.5f), 0, new[] { .213f, .213f, .376f, .376f }, 0f, 0f);
            yield return Case("C", "LH LF RF", com, 0, new[] { .232f, .436f, .419f }, 0f, 0f);
            yield return Case("D", "LH RH LF", com, 0, new[] { .267f, .249f, .546f }, 0f, 0f);
            yield return Case("E", "LH RH LF", new Vector3(-0.2f, 1, 0.25f), 0, new[] { .275f, .227f, .558f }, 0f, 0f);
            yield return Case("F", "LH LF", com, 0, new[] { .361f, .723f }, .007f, .0306f);
            yield return Case("G", "LH RF", com, 0, new[] { .343f, .697f }, .0619f, .0854f);
            yield return Case("H", "LH RH", new Vector3(0, .9f, 0), 0, new[] { .5f, .5f }, 0f, .0625f);
            yield return Case("I", "LH RH LF RF", com, 0, new[] { .45f, .45f, .091f, .091f }, .0087f, .047f, true);
            yield return Case("J", "LH RH LF RF", com, 30, new[] { .249f, .249f, .302f, .302f }, 0f, 0f);
            yield return Case("L", "LH LF", com, 30, new[] { .499f, .614f }, .1146f, .1383f);
            yield return Case("M", "LH RF", com, 30, new[] { .488f, .598f }, .0839f, .1073f);
            yield return Case("K", "LH RH", new Vector3(0, .9f, 0), 0, new[] { .45f, .45f }, .1f, .1196f, true);
        }

        static TestCaseData Case(string name, string limbs, Vector3 com, float overhang, float[] loads,
            float residual, float wobble, bool weak = false) =>
            new TestCaseData(limbs, com, overhang, loads, residual, wobble, weak).SetName("Python case " + name);

        [TestCaseSource(nameof(Cases))]
        public void MatchesPython(string limbs, Vector3 com, float overhang, float[] loads, float residual, float wobble, bool weak)
        {
            Contact[] contacts = Build(limbs, overhang, weak);
            com = Tilt(com, overhang);
            var solver = new EffortSolver();

            float r = solver.Solve(contacts, contacts.Length, com, Vector3.up);
            Assert.That(r, Is.EqualTo(residual).Within(0.004f), "residual");
            for (int i = 0; i < loads.Length; i++)
                Assert.That(solver.Forces[i].magnitude, Is.EqualTo(loads[i]).Within(0.01f), "load " + i);

            float worst = 0;
            foreach (var push in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                worst = Mathf.Max(worst, solver.Solve(contacts, contacts.Length, com, Vector3.up - 0.1f * push));
            Assert.That(worst, Is.EqualTo(wobble).Within(0.005f), "wobble");
        }

        /// <summary>
        /// P11: friction pads on two walls one metre apart, or all on the left wall. The solver has no code for chimneys.
        /// Loads and residuals from chimney() in test_boards.py.
        /// </summary>
        [TestCase("LH RH LF RF", true, 0.7f, new[] { .482f, .482f, .482f, .482f }, 0f, TestName = "Chimney holds between two walls")]
        [TestCase("LH RH LF RF", false, 0.7f, new[] { .048f, .048f, .239f, .239f }, .8192f, TestName = "Same holds on one wall do not hold")]
        [TestCase("LH LF", true, 0.7f, new[] { .093f, .470f }, .8231f, TestName = "Chimney falls when one side lets go")]
        [TestCase("LH LF RF", true, 0.7f, new[] { .048f, .8f, .8f }, .1260f, TestName = "Chimney is out of balance without one hand")]
        [TestCase("LH RH LF RF", true, 0.4f, new[] { .8f, .8f, .8f, .8f }, .1015f, TestName = "Slippery chimney does not hold")]
        public void ChimneyMatchesPython(string limbs, bool twoWalls, float friction, float[] loads, float residual)
        {
            string[] names = limbs.Split(' ');
            var contacts = new Contact[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                bool left = names[i][0] == 'L', onLeftWall = left || !twoWalls;
                contacts[i] = new Contact
                {
                    Position = new Vector3(onLeftWall ? -0.5f : 0.5f, names[i][1] == 'H' ? 1.2f : 0.3f, left ? 0.15f : -0.15f),
                    Direction = onLeftWall ? Vector3.right : Vector3.left, Friction = friction, Capacity = Smear.Cap
                };
            }
            var solver = new EffortSolver();
            float r = solver.Solve(contacts, contacts.Length, new Vector3(0f, 0.8f, 0f), Vector3.up);
            Assert.That(r, Is.EqualTo(residual).Within(0.004f), "residual");
            for (int i = 0; i < loads.Length; i++)
                Assert.That(solver.Forces[i].magnitude, Is.EqualTo(loads[i]).Within(0.01f), "load " + names[i]);
        }

        [TestCase(0f, 1f, 0f, 1f)]
        [TestCase(0f, -1f, 0f, 0.35f)]
        [TestCase(1f, 0f, 0f, 0.6844f)]
        [TestCase(0.3f, 0.9f, -0.4f, 1f)]
        public void QualityMatchesPython(float x, float y, float z, float expected) =>
            Assert.That(GripQuality.Evaluate(new Vector3(0, 1, -0.2f), 0.6f, new Vector3(x, y, z)), Is.EqualTo(expected).Within(1e-3f));

        [Test]
        public void WarmStartMatchesColdSolveAfterSmallMove()
        {
            Contact[] contacts = Build("LH RH LF", 0, false);
            var warm = new EffortSolver();
            var cold = new EffortSolver();
            warm.Solve(contacts, 3, new Vector3(0, 1, 0.25f), Vector3.up);
            var moved = new Vector3(0.02f, 1.01f, 0.26f);
            warm.Solve(contacts, 3, moved, Vector3.up, 3, 20, true);
            cold.Solve(contacts, 3, moved, Vector3.up);
            for (int i = 0; i < 3; i++)
                Assert.That((warm.Forces[i] - cold.Forces[i]).magnitude, Is.LessThan(0.02f));
        }

        /// <summary>A second without balance must not leave anything behind once the body stands well again.</summary>
        [Test]
        public void BalanceIsSeenAtOnceAfterALongLackOfIt()
        {
            Contact[] contacts = Build("LH RH LF", 0, false);
            var good = new Vector3(0, 1, 0.25f);
            var solver = new EffortSolver();
            solver.Solve(contacts, 3, good, Vector3.up);
            for (int i = 0; i < 100; i++) solver.Solve(contacts, 3, new Vector3(1.2f, 1, 0.5f), Vector3.up, 3, 20, true);
            float residual = 1f;
            for (int i = 0; i < 10; i++) residual = solver.Solve(contacts, 3, good, Vector3.up, 3, 20, true);
            Assert.That(residual, Is.LessThan(0.02f));
        }

        static Contact[] Build(string limbs, float overhang, bool weak)
        {
            var result = new List<Contact>();
            foreach (string name in limbs.Split(' '))
            {
                int limb = System.Array.IndexOf(new[] { "LH", "RH", "LF", "RF" }, name);
                Hold hold = limb < 2 ? (weak ? Crimp : Jug) : (weak ? Smear : Foothold);
                result.Add(new Contact
                {
                    Position = Tilt(Positions[limb], overhang), Direction = Tilt(hold.G, overhang),
                    Friction = hold.Mu, Capacity = hold.Cap
                });
            }
            return result.ToArray();
        }

        static Vector3 Tilt(Vector3 p, float degrees)
        {
            float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return new Vector3(p.x, c * p.y - s * p.z, s * p.y + c * p.z);
        }
    }
}
