using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>
    /// One type of hold in the same situations as all the others. Everything around it stays the same, so the numbers can be compared.
    /// Measured once, and the tests and the table for the cards read the same record.
    /// </summary>
    sealed class HoldTrial
    {
        public const int Turns = 8;
        const float HandHeight = 1.5f, FootHeight = 0.1f, Steep = 20f;

        static readonly Lazy<HoldTrial[]> Measured = new Lazy<HoldTrial[]>(() =>
            HoldCatalog.All.AsParallel().AsOrdered().Select(spec => new HoldTrial(spec)).ToArray());

        /// <summary>In the order of the catalogue.</summary>
        public static IReadOnlyList<HoldTrial> All => Measured.Value;
        public static HoldTrial Get(HoldKind kind) => All.First(trial => trial.Spec.Kind == kind);

        public readonly HoldSpec Spec;
        /// <summary>
        /// Use of the only hand that holds on, plus the balance that is missing: above 1 the climber falls. Both are needed, because the use
        /// ends at 1. With both hands on the holds the legs carry everything and every hold looks the same.
        /// </summary>
        public readonly float OneHand, OneHandSteep;
        /// <summary>
        /// The same for both hands on the overhang, with the hold turned by 45 degrees more every time. The body stays in one place here:
        /// a body that may look for a better one hides the direction of the hold.
        /// </summary>
        public readonly float[] Dial;
        /// <summary>Four limbs on the vertical wall: speed of the hips and the strongest trembling.</summary>
        public float RestSpeed { get; private set; }
        public float RestTremble { get; private set; }
        /// <summary>The strongest trembling with both hands on one hold, or -1 when they do not fit.</summary>
        public float SharedTremble { get; private set; } = -1f;
        /// <summary>One hand on the overhang and the hold upside down: what the picture blames, from 0 to 1.</summary>
        public readonly float BlamedHand, BlamedFoot;

        HoldTrial(HoldSpec spec)
        {
            Spec = spec;
            Dial = Enumerable.Range(0, Turns).AsParallel().AsOrdered().Select(k => Strain(Rest(45f * k, Steep, new ClimberTuning { hipAssist = 0f }))).ToArray();
            OneHand = Strain(Rest(0f, 0f, right: -1));
            OneHandSteep = Strain(Rest(0f, Steep, right: -1));

            ClimberSimulation still = Rest(0f, 0f);
            RestTremble = Tremble(still, () => RestSpeed = Mathf.Max(RestSpeed, still.Velocity.magnitude));
            if (spec.Data.TwoHands)
            {
                List<HoldData> holds = Station(new HoldPlacement(spec.Kind, 0f, HandHeight), new HoldPlacement(spec.Kind, 0f, HandHeight));
                SharedTremble = Tremble(Create(holds, 0f, new[] { 0, 0, 2, 3 }).Wait(3f));
            }

            ClimberSimulation wrong = Rest(180f, Steep);
            var feedback = new ClimberFeedback();
            wrong.Hold(LiftRightHand, 100, () => feedback.Step(wrong, Dt));
            BlamedHand = feedback.Slip(Limb.LeftHand);
            BlamedFoot = Mathf.Max(feedback.Slip(Limb.LeftFoot), feedback.Slip(Limb.RightFoot));
        }

        /// <summary>A pair of these holds with the best partners: large footholds under hands, jugs above feet.</summary>
        ClimberSimulation Rest(float turn, float overhang, ClimberTuning tuning = null, int right = 1)
        {
            HoldKind hand = Spec.Data.ForHands ? Spec.Kind : HoldKind.Jug, foot = Spec.Data.ForHands ? HoldKind.Foothold : Spec.Kind;
            float handTurn = Spec.Data.ForHands ? turn : 0f, footTurn = turn - handTurn;
            var holds = new[]
            {
                HoldLab.Place(hand, -1f, HandHeight, handTurn), HoldLab.Place(hand, 1f, HandHeight, handTurn),
                HoldLab.Place(foot, -1f, FootHeight, footTurn), HoldLab.Place(foot, 1f, FootHeight, footTurn)
            };
            return Create(holds.Select(hold => hold.ToData()).ToList(), overhang, new[] { 0, right, 2, 3 }, tuning).Wait(3f);
        }

        static float Tremble(ClimberSimulation sim, Action check = null)
        {
            var feedback = new ClimberFeedback();
            float strongest = 0f;
            sim.Hold(default, 50, () =>
            {
                feedback.Step(sim, Dt);
                for (int i = 0; i < 4; i++) strongest = Mathf.Max(strongest, feedback.Tremble((Limb)i));
                check?.Invoke();
            });
            return strongest;
        }

        static float Strain(ClimberSimulation sim) => sim.HandUse() + Mathf.Max(0f, sim.Residual - sim.Tuning.residualTolerance);

        public override string ToString() => $"{Spec.Kind,-12} jedna ręka: pion {OneHand:F2}, 20° {OneHandSteep:F2}, obrót co 45°: {string.Join(" ", Dial.Select(use => $"{use:F2}"))}   " +
            $"postój: {RestSpeed * 1000f:F0} mm/s, drżenie {RestTremble:F2}, dwie ręce na jednym {SharedTremble:F2}   odwrócony: wina ręki {BlamedHand:F2}, stopy {BlamedFoot:F2}";
    }
}
