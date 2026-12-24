using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>P3 against P1: the same jugs, but the feet stand on a smooth wall. Legs matter more than arms.</summary>
    [Category(Group.Boards)]
    public class SmearTests
    {
        [Test]
        public void HandsWorkMuchHarderOnSmears()
        {
            Ascent steps = Ascents.Get("P1", Tempo.Calm), smears = Ascents.Get("P3", Tempo.Calm);
            Assert.That(smears.HandUse, Is.GreaterThan(1.8f * steps.HandUse), $"P1 {steps}\nP3 {smears}");
        }

        [TestCase(0.7f), TestCase(1f), TestCase(1.3f)]
        public void TiredHandsLetGoOnSmearsButNotOnFootholds(float airTime)
        {
            VirtualPlayerReport steps = null, smears = null;
            Parallel.Invoke(() => steps = ClimbTiring("P1", airTime), () => smears = ClimbTiring("P3", airTime));
            TestContext.WriteLine($"P1 {steps}\nP3 {smears}");
            Assert.That(steps.ReachedTop, Is.True);
            Assert.That(steps.GraceUsed, Is.LessThan(0.05f));
            Assert.That(smears.FallMove + 1, Is.InRange(4, smears.Moves - 4));
        }

        static VirtualPlayerReport ClimbTiring(string name, float airTime)
        {
            BoardLayout board = BoardLayouts.Get(name);
            List<HoldData> fresh = board.Data(), holds = board.Data();
            ClimberSimulation sim = Create(holds, board.Overhang, board.Start).Wait(1.5f);
            var climber = new VirtualPlayer(holds, board.Moves, new PlayerStyle { Settle = 0.4f, AirTime = airTime });
            float[] energy = { 1f, 1f, 1f, 1f };
            while (!climber.Done && climber.Report.FallMove < 0)
            {
                climber.Step(sim, Dt);
                Tire(sim, fresh, holds, energy);
            }
            return climber.Report;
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
                float left = critical + (1f - critical) * energy[i];
                hold.HandCapacity *= left;
                hold.FootCapacity *= left;
                holds[sim.HoldOf(limb)] = hold;
            }
        }
    }
}
