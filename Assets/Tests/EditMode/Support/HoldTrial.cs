using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>
    /// One type of hold, or one turned around, in the same situations as all the others. Everything around it stays the same, so the numbers can be compared.
    /// Measured once, and the tests and the table for the cards read the same record.
    /// </summary>
    sealed class HoldTrial
    {
        public const int Turns = 8;
        public const float Belly = 1.2f, Overhead = 1.7f, Steep = 20f;
        const float HandHeight = 1.5f, FootHeight = 0.1f;

        static readonly Lazy<HoldTrial[]> Measured = new Lazy<HoldTrial[]>(() =>
            HoldLab.Uses.AsParallel().AsOrdered().Select(use => new HoldTrial(use)).ToArray());

        /// <summary>In the order of HoldLab.Uses.</summary>
        public static IReadOnlyList<HoldTrial> All => Measured.Value;
        public static HoldTrial Get(HoldUse use) => All.First(trial => trial.Use == use);

        public readonly HoldUse Use;
        /// <summary>
        /// Use of the only hand that holds on, plus the balance that is missing: above 1 the climber falls. Both are needed, because the use
        /// ends at 1. With both hands on the holds the legs carry everything and every hold looks the same.
        /// </summary>
        public readonly float OneHand, OneHandSteep;
        /// <summary>One hand on the vertical wall with the hold in front of the belly and above the head.</summary>
        public readonly float OneHandLow, OneHandHigh;
        /// <summary>
        /// The same for both hands on the overhang, with the hold turned by 45 degrees more every time. The body stays in one place here:
        /// a body that may look for a better one hides the direction of the hold. Empty for a turned use: it would be the same dial.
        /// </summary>
        public readonly float[] Dial;
        /// <summary>What was wrong with an elbow, a knee or a wrist in the eight turns, or null.</summary>
        public readonly string BadJoint;
        /// <summary>For a hold for hands: one hand on a jug of the vertical wall and the feet on two of these holds. Else -1.</summary>
        public readonly float AsStep = -1f;
        /// <summary>Both hands on the vertical wall: use of the one that works harder.</summary>
        public readonly float BothHands;
        /// <summary>Four limbs on the vertical wall: speed of the hips and the strongest trembling.</summary>
        public float RestSpeed { get; private set; }
        public float RestTremble { get; private set; }
        /// <summary>The strongest trembling with both hands on one hold, or -1 when they do not fit.</summary>
        public float SharedTremble { get; private set; } = -1f;
        /// <summary>One hand on the overhang and the hold upside down: what the picture blames, from 0 to 1.</summary>
        public readonly float BlamedHand, BlamedFoot;

        HoldTrial(HoldUse use)
        {
            Use = use;
            HoldSpec spec = use.Spec;
            ClimberSimulation[] turned = Enumerable.Range(0, use.IsTurned ? 0 : Turns).AsParallel().AsOrdered()
                .Select(k => Rest(use, 45f * k, Steep, tuning: new ClimberTuning { fatigue = false, canFall = false, hipAssist = 0f })).ToArray();
            Dial = turned.Select(Strain).ToArray();
            BadJoint = turned.Select(sim => sim.BadJoint()).FirstOrDefault(joint => joint != null);
            OneHand = Strain(Rest(use, right: -1));
            OneHandSteep = Strain(Rest(use, overhang: Steep, right: -1));
            OneHandLow = Strain(Rest(use, right: -1, height: Belly));
            OneHandHigh = Strain(Rest(use, right: -1, height: Overhead));
            if (use.IsType && spec.ForHands) AsStep = Strain(Rest(new HoldUse("", "", spec, HoldGroup.Feet, 0f, true), right: -1));

            ClimberSimulation still = Rest(use);
            BothHands = still.HandUse();
            RestTremble = Tremble(still, () => RestSpeed = Mathf.Max(RestSpeed, still.Velocity.magnitude));
            if (spec.Data.TwoHands && !use.OnFeet)
            {
                List<HoldData> holds = Station(new HoldPlacement(spec.Kind, 0f, HandHeight, use.Turn), new HoldPlacement(spec.Kind, 0f, HandHeight, use.Turn));
                SharedTremble = Tremble(Create(holds, 0f, new[] { 0, 0, 2, 3 }).Wait(3f));
            }

            ClimberSimulation wrong = Rest(use, 180f - use.Turn, Steep);
            var feedback = new ClimberFeedback();
            wrong.Hold(LiftRightHand, 100, () => feedback.Step(wrong, Dt));
            BlamedHand = feedback.Slip(Limb.LeftHand);
            BlamedFoot = Mathf.Max(feedback.Slip(Limb.LeftFoot), feedback.Slip(Limb.RightFoot));
        }

        /// <summary>A pair of these holds with the best partners: large footholds under hands, jugs above feet.</summary>
        /// <param name="right">1 when the right hand holds on, -1 when only the left one does.</param>
        public static ClimberSimulation Rest(HoldUse use, float turn = 0f, float overhang = 0f, int right = 1, float height = HandHeight, ClimberTuning tuning = null)
        {
            bool hands = !use.OnFeet;
            HoldUse hand = hands ? use : HoldLab.Get(HoldKind.Jug), foot = hands ? HoldLab.Get(HoldKind.Foothold) : use;
            float handTurn = hands ? turn : 0f, footTurn = turn - handTurn;
            var holds = new[]
            {
                HoldLab.Place(hand, -1f, height, handTurn), HoldLab.Place(hand, 1f, height, handTurn),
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

        public override string ToString() => $"{Use.Name,-14} jedna ręka: pion {OneHand:F2}, 20° {OneHandSteep:F2}, brzuch {OneHandLow:F2}, nad głową {OneHandHigh:F2}, dwie: {BothHands:F2}, obrót co 45°: {string.Join(" ", Dial.Select(use => $"{use:F2}"))}   " +
            $"postój: {RestSpeed * 1000f:F0} mm/s, drżenie {RestTremble:F2}, dwie ręce na jednym {SharedTremble:F2}   jako stopień {AsStep:F2}   odwrócony: wina ręki {BlamedHand:F2}, stopy {BlamedFoot:F2}";
    }
}
