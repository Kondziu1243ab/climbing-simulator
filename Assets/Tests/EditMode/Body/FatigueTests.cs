using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Limbs get tired and rest as in fatigue_model.py, and the body protects a tired limb on its own (plan 3.1).</summary>
    [Category(Group.Body)]
    public class FatigueTests
    {
        static readonly ClimberTuning Game = new ClimberTuning();

        [Test]
        public void LimbsGetTiredInTheGame() => Assert.That(Game.fatigue, Is.True, "the other tests turn it off, so nothing else would notice");

        static float SecondsToSlip(float use, float dt = Dt)
        {
            float energy = 1f, seconds = 0f;
            for (; Fatigue.Strength(energy, Game) >= use && seconds < 600f; seconds += dt) energy = Fatigue.Step(energy, use, dt, Game);
            return seconds;
        }

        /// <summary>Seconds from fatigue_model.py.</summary>
        [TestCase(0.9f, 1.68f), TestCase(0.75f, 5.77f), TestCase(0.6f, 14.77f), TestCase(0.5f, 30.77f)]
        public void GripSlipsAfterTheSameTimeAsInTheModel(float use, float seconds)
        {
            Assert.That(SecondsToSlip(use), Is.EqualTo(seconds).Within(0.05f * seconds));
            Assert.That(SecondsToSlip(use, 2f * Dt), Is.EqualTo(SecondsToSlip(use)).Within(0.01f * seconds + 2f * Dt), "a longer step must not change it");
        }

        [Test]
        public void LightLoadNeverTires()
        {
            Assert.That(SecondsToSlip(0.34f), Is.GreaterThan(599f));
            Assert.That(Fatigue.Step(1f, 0.34f, 10f, Game), Is.EqualTo(1f));
        }

        [TestCase(0f, 7.35f), TestCase(0.17f, 14.29f)]
        public void RestTakesTheSameTimeAsInTheModel(float use, float seconds)
        {
            float energy = 0.2f, time = 0f;
            for (; energy < 0.8f && time < 100f; time += Dt) energy = Fatigue.Step(energy, use, Dt, Game);
            Assert.That(time, Is.EqualTo(seconds).Within(0.05f * seconds));
        }

        /// <summary>Owner, 2026-12-24: energy has to come back as fast as it goes away. Hanging on jugs against holding on to something hard.</summary>
        [Test]
        public void JugsGiveBackAsFastAsHardHoldsTake()
        {
            float lost = 0.5f - Fatigue.Step(0.5f, 0.6f, 1f, Game), back = Fatigue.Step(0.5f, 0.17f, 1f, Game) - 0.5f;
            Assert.That(back, Is.EqualTo(lost).Within(0.1f * lost));
            Assert.That(Fatigue.Step(0.9f, 0.17f, 1f, Game) - 0.9f, Is.EqualTo(back).Within(1e-4f), "the last part comes back as fast as the first one");
        }

        [Test]
        public void EmptyLimbStillHoldsAThird()
        {
            float energy = 1f;
            for (int i = 0; i < 6000; i++) energy = Fatigue.Step(energy, 1f, Dt, Game);
            Assert.That(energy, Is.Zero);
            Assert.That(Fatigue.Strength(energy, Game), Is.EqualTo(0.35f));
        }

        /// <summary>Hangs on the left hand with the right one next to its hold, then takes it again.</summary>
        static ClimberSimulation AfterHangingOnTheLeftHand(HoldKind hand, float seconds, ClimberTuning tuning)
        {
            ClimberSimulation sim = Create(Station(hand, 0.25f, 1.5f), tuning: tuning).Wait(2f);
            sim.Hold(new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up }, 8).Hold(LiftRightHand, Mathf.RoundToInt(seconds / Dt) - 16);
            return sim.Hold(new ClimberInput { Selected = Limb.RightHand, Move = Vector2.down }, 8);
        }

        [Test]
        public void TiredHandGivesItsWeightToTheOtherOne()
        {
            const HoldKind hand = HoldKind.Sloper;
            const float seconds = 6f;
            ClimberSimulation tired = AfterHangingOnTheLeftHand(hand, seconds, new ClimberTuning());
            Assert.That(tired.Energy(Limb.LeftHand), Is.LessThan(0.7f));
            Assert.That(tired.Energy(Limb.RightHand), Is.GreaterThan(0.95f), "a hand in the air rests");
            tired.Wait(1.5f);
            Assert.That(tired.State(Limb.RightHand), Is.EqualTo(LimbState.Planted));
            Assert.That(tired.Force(Limb.LeftHand).magnitude, Is.LessThan(0.85f * tired.Force(Limb.RightHand).magnitude));

            ClimberSimulation rested = AfterHangingOnTheLeftHand(hand, seconds, Rested).Wait(1.5f);
            Assert.That(rested.Force(Limb.LeftHand).magnitude, Is.EqualTo(rested.Force(Limb.RightHand).magnitude).Within(0.02f));
        }

        /// <summary>The load counts against the rested grip. Against the tired one a limb would empty itself faster and faster, also at a light load.</summary>
        [Test]
        public void LoadCountsAgainstTheRestedGrip()
        {
            ClimberSimulation sim = Create(Station(HoldKind.Sloper, 0.25f, 1.5f), tuning: new ClimberTuning()).Wait(2f);
            float energy = sim.Energy(Limb.LeftHand), capacity = HoldCatalog.Get(HoldKind.Sloper).Data.Capacity(Limb.LeftHand);
            for (int i = 0; i < 600; i++)
            {
                sim.Hold(LiftRightHand, 1);
                energy = Fatigue.Step(energy, sim.Force(Limb.LeftHand).magnitude / (capacity * sim.Quality(Limb.LeftHand)), Dt, Game);
            }
            Assert.That(energy, Is.LessThan(0.75f), "the hand has to be tired, or both ways are the same");
            Assert.That(sim.Energy(Limb.LeftHand), Is.EqualTo(energy).Within(0.01f));
        }

        /// <summary>Quality tells about the angle, and the feedback blames the hold with it. A tired hand must not look like a badly placed one.</summary>
        [Test]
        public void FatigueIsNotABadAngle()
        {
            ClimberSimulation sim = Create(Station(HoldKind.Sloper, 0.25f, 1.5f), tuning: new ClimberTuning()).Wait(2f);
            float before = sim.Quality(Limb.LeftHand), use = sim.Hold(LiftRightHand, 100).Use(Limb.LeftHand);
            sim.Hold(LiftRightHand, 400);
            Assert.That(sim.Energy(Limb.LeftHand), Is.LessThan(0.8f));
            Assert.That(sim.Use(Limb.LeftHand), Is.GreaterThan(use), "the same load is more for a tired hand");
            Assert.That(sim.Wait(1f).Quality(Limb.LeftHand), Is.EqualTo(before).Within(0.05f));
        }

        /// <summary>The same numbers as fatigue_model.py prints for half of the body on one leg.</summary>
        [TestCase(170f, 0.06f), TestCase(150f, 0.18f), TestCase(130f, 0.30f), TestCase(90f, 0.50f), TestCase(70f, 0.58f)]
        public void BentLegCostsAsInPython(float knee, float use)
        {
            float hipToAnkle = (BodyModel.Thigh + BodyModel.Shank) * Mathf.Sin(knee / 2f * Mathf.Deg2Rad);
            Assert.That(0.5f / Fatigue.MuscleLimit(hipToAnkle, Game), Is.EqualTo(use).Within(0.006f));
        }

        /// <summary>Low jugs keep the body in a crouch. The footholds are the best ones, so only the thighs can get tired.</summary>
        [Test]
        public void CrouchTiresTheLegs()
        {
            ClimberSimulation sim = Create(Station(HoldKind.Jug, 0.25f, 0.8f), tuning: new ClimberTuning()).Wait(10f);
            float knee = Vector3.Angle(sim.Pose.Root[2] - sim.Pose.Middle[2], sim.Pose.End[2] - sim.Pose.Middle[2]);
            Assert.That(knee, Is.LessThan(110f), "not a crouch");
            Assert.That(sim.Energy(Limb.LeftFoot), Is.LessThan(0.85f));
            Assert.That(sim.Energy(Limb.LeftHand), Is.GreaterThan(0.99f), "the hands only keep the balance");
        }

        /// <summary>Only a straight leg rests, so who stands must stay standing. The empty thighs used to sink into a crouch (knee 34) and never came back.</summary>
        [Test]
        public void EmptyLegsStayStraight()
        {
            ClimberSimulation sim = Create(Station(HoldKind.Jug, 0.25f, 0.95f), tuning: new ClimberTuning()).Wait(2f);
            Assert.That(Knee(sim), Is.GreaterThan(150f), "not standing");
            sim.SetEnergy(Limb.LeftFoot, 0.1f);
            sim.SetEnergy(Limb.RightFoot, 0.1f);
            Assert.That(Knee(sim.Wait(10f)), Is.GreaterThan(100f));
            Assert.That(sim.Energy(Limb.LeftFoot), Is.GreaterThan(0.2f));

            static float Knee(ClimberSimulation sim) => Vector3.Angle(sim.Pose.Root[2] - sim.Pose.Middle[2], sim.Pose.End[2] - sim.Pose.Middle[2]);
        }

        [Test]
        public void StandingOnGoodHoldsRests()
        {
            ClimberSimulation sim = Create(Station(HoldKind.Jug, 0.25f, 1.5f), tuning: new ClimberTuning()).Hold(LiftRightHand, 1000);
            for (int i = 0; i < 4; i++) Assert.That(sim.Energy((Limb)i), Is.GreaterThan(0.99f), $"{(Limb)i} after ten seconds on one hand");
        }
    }
}
