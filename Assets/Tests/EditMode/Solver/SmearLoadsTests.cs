using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>P3 against P1 in the solver alone: the same jugs, but the feet stand on a smooth wall.</summary>
    [Category(Group.Solver)]
    public class SmearLoadsTests
    {
        /// <summary>Loads from test_boards.py in the first row, centre of mass at (0, 0.9, 0.25).</summary>
        [TestCase("P3", 0.446f, 0.109f)]
        [TestCase("P1", 0.178f, 0.357f)]
        public void RestingLoadsMatchPython(string board, float hand, float foot)
        {
            Contact[] contacts = Contacts(board, new Vector3(0f, 0.9f, 0.25f), 0b1111);
            var solver = new EffortSolver();
            Assert.That(solver.Solve(contacts, 4, new Vector3(0f, 0.9f, 0.25f), Vector3.up), Is.LessThan(0.004f));
            for (int i = 0; i < 4; i++)
                Assert.That(solver.Forces[i].magnitude, Is.EqualTo(i < 2 ? hand : foot).Within(0.01f), ((Limb)i).ToString());
        }

        [Test]
        public void OneHandOnSmearsIsAtItsLimitAsInPython()
        {
            var com = new Vector3(0f, 0.9f, 0.25f);
            var solver = new EffortSolver();
            Assert.That(solver.Solve(Contacts("P3", com, 0b1101), 3, com, Vector3.up), Is.EqualTo(0.053f).Within(0.005f));
            Assert.That(solver.Solve(Contacts("P1", com, 0b1101), 3, com, Vector3.up), Is.LessThan(0.004f));
        }

        static Contact[] Contacts(string board, Vector3 com, int mask)
        {
            List<HoldData> holds = BoardLayouts.Get(board).Data();
            return Enumerable.Range(0, 4).Where(i => (mask & (1 << i)) != 0).Select(i =>
            {
                HoldData hold = holds[i];
                Vector3 axis = hold.Position - (com - Vector3.up * BodyModel.SimpleComHeight + BodyModel.Root((Limb)i));
                return new Contact
                {
                    Position = hold.Position, Direction = hold.Direction, Friction = hold.Friction,
                    Capacity = hold.Capacity((Limb)i) * GripQuality.Evaluate(hold.Direction, hold.Friction, i < 2 ? axis : -axis)
                };
            }).ToArray();
        }
    }
}
