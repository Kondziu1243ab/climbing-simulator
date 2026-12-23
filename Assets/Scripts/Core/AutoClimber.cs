using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// Climbs a list of moves through the same input as a person: hold the button, steer to the hold, let go, wait.
    /// Tests use it to measure boards.
    /// </summary>
    public sealed class AutoClimber
    {
        /// <summary>Seconds without balance before a fall, as in test_boards.py. Falling itself comes in stage 3.</summary>
        public const float Grace = 0.8f;
        const float GraceReturn = 0.25f, SteerGain = 12f, WarmUp = 1.5f;

        readonly IReadOnlyList<HoldData> holds;
        readonly IReadOnlyList<ClimbMove> moves;
        readonly float pace, settle, limit, airTime;
        int index, moveSteps;
        float moveTime, settleTime, grace;
        bool steering;

        public AutoClimberReport Report { get; }
        public bool Done => index >= moves.Count;

        /// <param name="pace">Shortest time of one move in seconds.</param>
        /// <param name="settle">Wait after letting go of the button.</param>
        /// <param name="limit">Gives up a hold that was not reached in this time.</param>
        /// <param name="airTime">Keeps the button down at least this long. People are slower than the default.</param>
        public AutoClimber(IReadOnlyList<HoldData> holds, IReadOnlyList<ClimbMove> moves, float pace = 1f, float settle = 0.2f,
            float limit = 2f, float airTime = 0f)
        {
            this.holds = holds;
            this.moves = moves;
            this.pace = pace;
            this.settle = settle;
            this.limit = limit;
            this.airTime = airTime;
            Report = new AutoClimberReport();
            foreach (ClimbMove move in moves)
                if (move.Hold >= 0 || move.Touched.HasValue) Report.Moves++;
            Begin();
        }

        /// <summary>Climbs a whole board at once. A board with a finish is climbed as a run: countdown, clock, touch.</summary>
        /// <param name="extraSteps">Later start. The result must not depend on it.</param>
        /// <param name="watch">Called before the first move and after every step from there on.</param>
        public static AutoClimberReport Climb(BoardLayout board, ClimberTuning tuning = null, float pace = 1f, int extraSteps = 0,
            float dt = 0.01f, float airTime = 0f, Action<ClimberSimulation> watch = null)
        {
            List<HoldData> holds = board.Data();
            var sim = new ClimberSimulation(holds, board.Start, board.Up, tuning ?? new ClimberTuning());
            for (int i = Mathf.RoundToInt(WarmUp / dt) + extraSteps; i > 0; i--) sim.Step(default, dt);
            watch?.Invoke(sim);
            var climber = new AutoClimber(holds, board.Moves, pace, airTime: airTime);
            Run run = board.Finish.HasValue ? new Run(board.Finish.Value) : null;
            run?.Begin();
            while (run?.State == RunState.Countdown)
            {
                sim.Step(default, dt);
                run.Step(sim, dt);
                watch?.Invoke(sim);
            }
            while (!climber.Done && run?.State != RunState.Finished)
            {
                climber.Step(sim, dt);
                run?.Step(sim, dt);
                watch?.Invoke(sim);
            }
            if (run?.State == RunState.Finished)
            {
                climber.Report.Done++;
                climber.Report.RunSeconds = run.Seconds;
            }
            return climber.Report;
        }

        /// <summary>Use instead of ClimberSimulation.Step.</summary>
        public void Step(ClimberSimulation sim, float dt)
        {
            sim.Step(Input(sim), dt);
            Record(sim, dt);
            if (!Done) Advance(sim, dt);
        }

        void Begin()
        {
            moveTime = settleTime = 0f;
            moveSteps = 0;
            steering = !Done && (moves[index].Hold >= 0 || moves[index].Touched.HasValue);
        }

        ClimberInput Input(ClimberSimulation sim)
        {
            if (!steering) return default;
            ClimbMove move = moves[index];
            Vector2 offset = (move.Touched ?? (Vector2)holds[move.Hold].Position) - (Vector2)sim.Aim;
            // The aim starts at the limb only after the button is pressed.
            Vector2 stick = moveSteps == 0 ? Vector2.zero : Vector2.ClampMagnitude(offset * SteerGain, 1f);
            return new ClimberInput { Selected = move.Limb, Move = stick };
        }

        void Advance(ClimberSimulation sim, float dt)
        {
            ClimbMove move = moves[index];
            moveSteps++;
            moveTime += dt;
            if (steering)
            {
                if (moveSteps > 1 && moveTime >= airTime && (move.Hold >= 0 && sim.Candidate == move.Hold || moveTime >= limit)) steering = false;
                return;
            }
            settleTime += dt;
            const float rounding = 1e-4f;
            if (settleTime + rounding < settle || moveTime + rounding < Mathf.Max(pace, move.RestSeconds)) return;
            // Nobody lets go of the next hold before this one holds. The simulation gives up a hold that stays out of reach.
            if (sim.State(move.Limb) == LimbState.Placing) return;
            if (move.Hold >= 0)
            {
                if (sim.HoldOf(move.Limb) == move.Hold && sim.State(move.Limb) == LimbState.Planted) Report.Done++;
                else if (Report.FirstMiss < 0) Report.FirstMiss = index;
            }
            else if (move.Touched.HasValue && Report.FirstMiss < 0) Report.FirstMiss = index;   // a touch ends the run before this
            index++;
            Begin();
        }

        void Record(ClimberSimulation sim, float dt)
        {
            Report.Seconds += dt;
            Report.MaxResidual = Mathf.Max(Report.MaxResidual, sim.Residual);
            for (int i = 0; i < 4; i++) Report.MaxUse = Mathf.Max(Report.MaxUse, sim.Use((Limb)i));
            // Grace runs out faster than it comes back.
            float over = sim.Residual / sim.Tuning.residualTolerance;
            grace = over > 1f ? grace + dt * over : Mathf.Max(0f, grace - GraceReturn * dt);
            Report.GraceUsed = Mathf.Max(Report.GraceUsed, grace);
            if (Report.FallMove < 0 && grace > Grace) Report.FallMove = index;
        }
    }

    /// <summary>What happened during an ascent.</summary>
    public sealed class AutoClimberReport
    {
        public int Moves, Done;
        /// <summary>First move that did not end on its hold, or -1.</summary>
        public int FirstMiss = -1;
        /// <summary>Move in which the grace ran out, or -1.</summary>
        public int FallMove = -1;
        public float Seconds, MaxUse, MaxResidual, GraceUsed;
        /// <summary>Official time from the start to the touch, or -1.</summary>
        public float RunSeconds = -1f;

        public bool ReachedTop => Done == Moves && FallMove < 0;

        public override string ToString() =>
            $"{(ReachedTop ? "góra " : FallMove >= 0 ? $"spada w {FallMove + 1}." : $"nie sięga w {FirstMiss + 1}.")}".PadRight(16) +
            $"ruch {Done,2}/{Moves,-2} {Seconds,5:F1} s   wykorzystanie {MaxUse:F2}   brak równowagi {MaxResidual:F2}   zapas łaski {GraceUsed:F2} s";
    }
}
