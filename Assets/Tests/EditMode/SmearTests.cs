using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>P3 against P1: the same jugs, but the feet stand on a smooth wall. Legs matter more than arms.</summary>
    public class SmearTests
    {
        const float Dt = 0.01f;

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

        [Test]
        public void HandsWorkMuchHarderOnSmears()
        {
            Ascent steps = Climb("P1", 0f, false), smears = Climb("P3", 0f, false);
            TestContext.WriteLine($"średnie wykorzystanie rąk: P1 {steps.HandUse:F2}, P3 {smears.HandUse:F2}");
            Assert.That(steps.Report.ReachedTop && smears.Report.ReachedTop, Is.True);
            Assert.That(smears.HandUse, Is.GreaterThan(1.8f * steps.HandUse));
        }

        /// <summary>
        /// One second per move in the air, as in test_boards.py. Python falls in move 6. Here the body moves over the foot that
        /// still holds and straightens the arm, so the hands last longer, but never to the top.
        /// </summary>
        [TestCase(0.7f), TestCase(1f), TestCase(1.3f)]
        public void TiredHandsLetGoOnSmearsButNotOnFootholds(float airTime)
        {
            Ascent steps = Climb("P1", airTime, true), smears = Climb("P3", airTime, true);
            TestContext.WriteLine($"P1 {steps.Report}\nP3 {smears.Report}");
            Assert.That(steps.Report.ReachedTop, Is.True);
            Assert.That(steps.Report.GraceUsed, Is.LessThan(0.05f));
            Assert.That(smears.Report.FallMove + 1, Is.InRange(4, smears.Report.Moves - 4));
        }

        struct Ascent { public AutoClimberReport Report; public float HandUse; }

        static Ascent Climb(string name, float airTime, bool tiring)
        {
            BoardLayout board = BoardLayouts.Get(name);
            List<HoldData> fresh = board.Data(), holds = board.Data();
            var sim = new ClimberSimulation(holds, board.Start, board.Up, new ClimberTuning());
            for (int i = 0; i < 150; i++) sim.Step(default, Dt);
            var climber = new AutoClimber(holds, board.Moves, settle: 0.4f, airTime: airTime);
            float[] energy = { 1f, 1f, 1f, 1f };
            float sum = 0f;
            int steps = 0;
            while (!climber.Done && climber.Report.FallMove < 0)
            {
                climber.Step(sim, Dt);
                sum += Mathf.Max(sim.Use(Limb.LeftHand), sim.Use(Limb.RightHand));
                steps++;
                if (tiring) Tire(sim, fresh, holds, energy);
            }
            return new Ascent { Report = climber.Report, HandUse = sum / steps };
        }

        /// <summary>
        /// Fatigue from fatigue_model.py (GAME), put in from outside by weakening the holds in use.
        /// The game gets it in plan 3.1. Then this helper should go.
        /// </summary>
        static void Tire(ClimberSimulation sim, List<HoldData> fresh, List<HoldData> holds, float[] energy)
        {
            const float critical = 0.35f, reserve = 8f, rest = 3f;
            for (int h = 0; h < holds.Count; h++) holds[h] = fresh[h];
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                float use = sim.Use(limb) * (critical + (1f - critical) * energy[i]);
                float rate = use > critical ? critical - use : rest * (critical - use) * (1f - energy[i]);
                energy[i] = Mathf.Clamp01(energy[i] + rate / reserve * Dt);
                HoldData hold = fresh[sim.HoldOf(limb)];
                hold.Capacity *= critical + (1f - critical) * energy[i];
                holds[sim.HoldOf(limb)] = hold;
            }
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
                    Capacity = hold.Capacity * GripQuality.Evaluate(hold.Direction, hold.Friction, i < 2 ? axis : -axis)
                };
            }).ToArray();
        }
    }
}
