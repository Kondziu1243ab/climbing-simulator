using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// Slipping: the limb that did not hold is off, and a moment is left to catch something. Falling: nothing holds any more, until the rope does.
    /// Returning: back to the last good holds. The player has no influence yet.
    /// </summary>
    public enum ClimberPhase { Holding, Slipping, Falling, Returning }

    /// <summary>
    /// What was wrong. Bent: the grips would do, but not the muscles of the bent limbs. All but the last four can be taken away one by one to see whether the body would have held.
    /// OffBalance: the same holds would do with the body in another place. WeakHolds: nothing would help. NoHold: no hand was on the wall.
    /// ShortJump: the hands did not get to the holds. OnPurpose: the player let go.
    /// </summary>
    public enum FallReason { BadAngle, Bent, Tired, BadFeet, TooFast, OffBalance, WeakHolds, NoHold, ShortJump, OnPurpose }

    /// <summary>Which limb did not hold, and why.</summary>
    public readonly struct FallReport
    {
        /// <summary>Null when no limb was at its limit: then the body as a whole came off.</summary>
        public readonly Limb? Limb;
        /// <summary>The hold it was on, or -1.</summary>
        public readonly int Hold;
        public readonly FallReason Reason;
        /// <summary>Without this one the climber would have held on too.</summary>
        public readonly FallReason? Also;

        public FallReport(Limb? limb, int hold, FallReason reason, FallReason? also = null)
        {
            Limb = limb;
            Hold = hold;
            Reason = reason;
            Also = also;
        }

        public override string ToString() => $"{(Limb.HasValue ? Limb.ToString() : "body")}: {Reason}{(Also.HasValue ? " and " + Also : "")}";
    }

    /// <summary>
    /// The end of the grace, the only cause of a fall. First the limb that did not hold lets go, so that everybody sees which one it was.
    /// If the balance does not come back in a moment, the whole body falls. When every limb had strength left, the body falls at once:
    /// a foot that stood firmly must not slip only because it carried the most.
    /// </summary>
    sealed class FallJudge
    {
        /// <summary>load / cap of a limb that did not hold. The player has seen it tremble.</summary>
        const float AtItsLimit = 0.9f;
        /// <summary>Grace that has to come back before the climber counts as holding on again: 0.2 s of balance.</summary>
        const float Steady = 0.05f;
        /// <summary>Missing balance of a body that holds on safely. In tolerances.</summary>
        const float Safe = 0.5f;
        /// <summary>A trouble is to blame when without it the body would have come at least this far on the way back to a safe balance.</summary>
        const float Guilty = 0.5f;
        /// <summary>Troubles this close to each other explain the fall equally well. Then the first one in FallReason wins.</summary>
        const float Equal = 0.1f;
        const int Troubles = 6;

        readonly ClimberBody body;
        readonly LimbControl limbs;
        readonly Balance balance;
        readonly float[] saved = new float[Troubles], missing = new float[Troubles];
        int next;

        public ClimberPhase Phase { get; private set; }
        /// <summary>The last limb that let go on its own, or null.</summary>
        public FallReport? LastSlip { get; private set; }
        public int SlipCount { get; private set; }
        /// <summary>Why the climber fell, or null. Only until the climber holds on again.</summary>
        public FallReport? Fall { get; private set; }
        public int Count { get; private set; }

        public FallJudge(ClimberBody body, LimbControl limbs, Balance balance)
        {
            this.body = body;
            this.limbs = limbs;
            this.balance = balance;
        }

        /// <summary>Call after the grace of this step is counted.</summary>
        public void Step()
        {
            ClimberTuning tuning = body.Tuning;
            if (Phase == ClimberPhase.Falling) return;
            LookForTheReason();
            if (Phase == ClimberPhase.Slipping && balance.GraceUsed <= tuning.grace - tuning.lastChance - Steady) Phase = ClimberPhase.Holding;
            if (balance.GraceUsed <= tuning.grace || !tuning.canFall) return;

            LimbData weakest = MostLoaded();
            if (weakest != null && weakest.Use < AtItsLimit) weakest = null;
            FallReport report = Phase == ClimberPhase.Slipping ? LastSlip.Value : Explain(weakest);
            bool others = weakest != null && (body.PlantedMask & ~(1 << (int)weakest.Id)) != 0;
            if (Phase == ClimberPhase.Holding && tuning.limbSlips && others)
            {
                Phase = ClimberPhase.Slipping;
                LastSlip = report;
                SlipCount++;
                body.MissingForce += weakest.Force;     // as after letting go on purpose, the others need a moment
                limbs.LetGo(weakest);
                balance.LeaveGrace(tuning.lastChance);
                return;
            }
            Drop(report);
        }

        /// <summary>A jump that did not reach its hold. Nothing holds the body any more, so it falls also when the grace is not counted.</summary>
        public void Miss(int hold) => Drop(new FallReport(null, hold, FallReason.ShortJump));

        public void LetGo() => Drop(new FallReport(null, -1, FallReason.OnPurpose));

        /// <summary>The rope has stopped the body, and it goes back to the wall.</summary>
        public void GetBack() => Phase = ClimberPhase.Returning;

        public void HoldOn()
        {
            Phase = ClimberPhase.Holding;
            Fall = null;
        }

        void Drop(in FallReport report)
        {
            Phase = ClimberPhase.Falling;
            Fall = report;
            Count++;
            foreach (LimbData limb in body.Limbs)
                if (limb.State != LimbState.Free) limbs.LetGo(limb);
        }

        LimbData MostLoaded()
        {
            LimbData most = null;
            foreach (LimbData limb in body.Limbs)
                if (limb.State == LimbState.Planted && (most == null || limb.Use > most.Use)) most = limb;
            return most;
        }

        /// <summary>
        /// While the balance is missing: would the body hold on without one of the troubles? One trouble per step, so all of them
        /// are looked at many times before the grace is gone, and it hardly costs anything.
        /// </summary>
        void LookForTheReason()
        {
            if (balance.GraceUsed == 0f)
            {
                System.Array.Clear(saved, 0, Troubles);
                System.Array.Clear(missing, 0, Troubles);
            }
            if (balance.Residual <= body.Tuning.residualTolerance || body.PlantedMask == 0) return;
            float way = balance.Residual - Safe * body.Tuning.residualTolerance;
            missing[next] += way;
            saved[next] += Mathf.Clamp(balance.Residual - balance.ResidualWithout((FallReason)next), 0f, way);
            next = (next + 1) % Troubles;
        }

        FallReport Explain(LimbData weakest)
        {
            if ((body.PlantedMask & 0b0011) == 0) return new FallReport(null, -1, FallReason.NoHold);
            int first = -1, second = -1;
            // Every limb that gives out leaves the body off balance, so this one counts only when nothing else explains the fall.
            for (int i = 0; i < (int)FallReason.OffBalance; i++)
            {
                float part = Part(i);
                if (part < Guilty) continue;
                if (first < 0 || part > Part(first) + Equal) { second = first; first = i; }
                else if (second < 0 || part > Part(second) + Equal) second = i;
            }
            Limb? limb = weakest?.Id;
            int hold = weakest?.Hold ?? -1;
            if (first < 0) return new FallReport(limb, hold, Part((int)FallReason.OffBalance) < Guilty ? FallReason.WeakHolds : FallReason.OffBalance);
            return new FallReport(limb, hold, (FallReason)first, second < 0 ? (FallReason?)null : (FallReason)second);
        }

        float Part(int trouble) => missing[trouble] > 0f ? saved[trouble] / missing[trouble] : 0f;
    }
}
