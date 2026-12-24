using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// Climbs a list of moves through the same input as a person: hold the button, steer to the hold, let go, wait.
    /// The only virtual player: tests, measurements and films use it, each with its PlayerStyle.
    /// </summary>
    public sealed class VirtualPlayer
    {
        const float WarmUp = 1.5f, Rounding = 1e-4f;

        enum Mistake { None, WrongHold, EarlyRelease, Hesitation }

        /// <summary>A move of the wall in the place that this player gives it.</summary>
        struct Planned
        {
            public ClimbMove Move;
            /// <summary>Number of the move on the wall, and the row it belongs to.</summary>
            public int Number, Row;
            public float Turn;
            public Mistake Mistake;
            /// <summary>How serious the mistake is, from 0 to 1.</summary>
            public float Size;
        }

        readonly IReadOnlyList<HoldData> holds;
        readonly PlayerStyle style;
        readonly List<Planned> plan;
        int index, looks, failures, sinceDecision;
        float moveTime, settleTime, pause, way;
        bool steering;
        int aimed;
        Vector2 target;
        ClimberInput held;

        public VirtualPlayerReport Report { get; } = new VirtualPlayerReport();
        /// <summary>How many moves are behind the player, missed ones too.</summary>
        public int Index => index;
        /// <summary>At the end of the moves, stuck, or off the wall.</summary>
        public bool Done { get; private set; }

        public VirtualPlayer(IReadOnlyList<HoldData> holds, IReadOnlyList<ClimbMove> moves, PlayerStyle style = null)
        {
            this.holds = holds;
            this.style = style ?? new PlayerStyle();
            plan = Plan(moves, this.style);
            Report.Moves = moves.Count(move => move.Hold >= 0 || move.Touched.HasValue);
            Done = plan.Count == 0;
            Begin();
        }

        /// <summary>Everything random is decided here, before the start. The pace must not change who goes wrong and where.</summary>
        static List<Planned> Plan(IReadOnlyList<ClimbMove> moves, PlayerStyle style)
        {
            const int everyLimb = 15;
            var random = new System.Random(style.Seed);
            var plan = new List<Planned>();
            for (int i = 0, row = 0, used = 0; i < moves.Count; i++)
            {
                // A row ends where a limb would move again. A rest and a touch stand alone.
                int limb = moves[i].Hold >= 0 ? 1 << (int)moves[i].Limb : everyLimb;
                if ((used & limb) != 0)
                {
                    row++;
                    used = 0;
                }
                used |= limb;
                // Always three numbers for a move, so that one chance does not change what the other ones do.
                double turn = random.NextDouble(), chance = random.NextDouble(), size = random.NextDouble();
                plan.Add(new Planned
                {
                    Move = moves[i], Number = i, Row = row, Size = (float)size,
                    Mistake = moves[i].Hold < 0 ? Mistake.None : MistakeFor((float)chance, style),
                    Turn = style.Order switch
                    {
                        MoveOrder.FeetFirst => moves[i].Limb.IsHand() ? 1f : 0f,
                        MoveOrder.HandsFirst => moves[i].Limb.IsHand() ? 0f : 1f,
                        MoveOrder.Mixed => (float)turn,
                        _ => 0f
                    }
                });
            }
            return plan.OrderBy(step => step.Row).ThenBy(step => step.Turn).ToList();
        }

        static Mistake MistakeFor(float chance, PlayerStyle style)
        {
            if (chance < style.WrongHold) return Mistake.WrongHold;
            if (chance < style.WrongHold + style.EarlyRelease) return Mistake.EarlyRelease;
            return chance < style.WrongHold + style.EarlyRelease + style.Hesitation ? Mistake.Hesitation : Mistake.None;
        }

        /// <summary>Climbs a whole board at once. A board with a finish is climbed as a run: countdown, clock, touch.</summary>
        /// <param name="extraSteps">Later start. The result must not depend on it.</param>
        /// <param name="watch">Called before the first move and after every step from there on.</param>
        public static VirtualPlayerReport Climb(BoardLayout board, PlayerStyle style = null, ClimberTuning tuning = null, int extraSteps = 0,
            float dt = 0.01f, Action<ClimberSimulation> watch = null)
        {
            List<HoldData> holds = board.Data();
            var sim = new ClimberSimulation(holds, board.Start, board.Up, tuning ?? new ClimberTuning());
            for (int i = Mathf.RoundToInt(WarmUp / dt) + extraSteps; i > 0; i--) sim.Step(default, dt);
            watch?.Invoke(sim);
            var player = new VirtualPlayer(holds, board.Moves, style);
            Run run = board.Finish.HasValue ? new Run(board.Finish.Value) : null;
            run?.Begin();
            while (run?.State == RunState.Countdown)
            {
                sim.Step(default, dt);
                run.Step(sim, dt);
                watch?.Invoke(sim);
            }
            while (!player.Done && run?.State != RunState.Finished)
            {
                player.Step(sim, dt);
                run?.Step(sim, dt);
                watch?.Invoke(sim);
            }
            if (run?.State == RunState.Finished)
            {
                player.Report.Done++;
                player.Report.RunSeconds = run.Seconds;
            }
            return player.Report;
        }

        /// <summary>Use instead of ClimberSimulation.Step.</summary>
        public void Step(ClimberSimulation sim, float dt)
        {
            if (sinceDecision == 0) held = Input(sim);
            sim.Step(held, dt);
            Record(sim, dt);
            if (++sinceDecision < style.Reaction) return;
            sinceDecision = 0;
            Look(sim, style.Reaction * dt);
        }

        /// <summary>What the hands do with the pad now. With a pad in Play Mode: call this, let the game run, then call Look.</summary>
        public ClimberInput Input(ClimberSimulation sim)
        {
            if (Done || pause > 0f || !steering) return default;
            Planned step = plan[index];
            Limb limb = step.Move.Limb;
            // The aim starts at the limb only after the button is pressed.
            if (sim.ActiveLimb != limb)
            {
                aimed = step.Mistake == Mistake.WrongHold ? NextTo(step.Move, sim) : step.Move.Hold;
                target = step.Move.Touched ?? (Vector2)holds[aimed].Position;
                way = Vector2.Distance(target, sim.Tip(limb));
                return new ClimberInput { Selected = limb };
            }
            Vector2 stick = Vector2.ClampMagnitude((target - (Vector2)sim.Aim) * style.Gain, 1f);
            return new ClimberInput { Selected = limb, Move = style.DeadZone ? AfterDeadZone(stick) : stick };
        }

        /// <summary>Sees what came out of the input in this time and decides what is next.</summary>
        public void Look(ClimberSimulation sim, float seconds)
        {
            Done |= sim.Phase == ClimberPhase.Falling;
            if (Done) return;
            if (pause > 0f)
            {
                pause -= seconds;
                return;
            }
            looks++;
            moveTime += seconds;
            Planned step = plan[index];
            if (steering)
            {
                if (looks == 1 || !LetsGo(step, sim)) return;
                steering = false;
                Report.LongestReach = Mathf.Max(Report.LongestReach, moveTime);
                return;
            }
            settleTime += seconds;
            if (settleTime + Rounding < style.Settle || moveTime + Rounding < Mathf.Max(style.Pace, step.Move.RestSeconds)) return;
            // Nobody lets go of the next hold before this one holds. The simulation gives up a hold that stays out of reach.
            // Through a real pad the released button itself needs a frame or two to get here.
            if (sim.ActiveLimb.HasValue || sim.State(step.Move.Limb) == LimbState.Placing) return;
            Judge(step, sim);
            pause = style.Rest;
            Begin();
        }

        void Begin()
        {
            moveTime = settleTime = 0f;
            looks = 0;
            steering = !Done && (plan[index].Move.Hold >= 0 || plan[index].Move.Touched.HasValue);
        }

        bool LetsGo(Planned step, ClimberSimulation sim)
        {
            // Until the button gets through a real pad, the aim still belongs to the limb before.
            if (step.Mistake == Mistake.EarlyRelease && sim.ActiveLimb == step.Move.Limb && Vector2.Distance(target, sim.Aim) < way * PlayerStyle.WayLeft(step.Size)) return true;
            float more = step.Mistake == Mistake.Hesitation ? PlayerStyle.Doubt(step.Size) : 0f;
            return moveTime >= style.AirTime + more && (aimed >= 0 && sim.Candidate == aimed || moveTime >= style.Limit + more);
        }

        /// <summary>Is the limb where it should be? If not, the player tries again, or makes the rest of the row first.</summary>
        void Judge(Planned step, ClimberSimulation sim)
        {
            ClimbMove move = step.Move;
            if (move.Hold < 0 && !move.Touched.HasValue || move.Hold >= 0 && sim.HoldOf(move.Limb) == move.Hold && sim.State(move.Limb) == LimbState.Planted)
            {
                if (move.Hold >= 0) Report.Done++;
                if (step.Mistake == Mistake.Hesitation) Report.Mistakes++;  // the other ones happened to end well
                Next();
                return;
            }
            if (step.Mistake != Mistake.None)
            {
                // It was the player, not the wall. Now without the mistake.
                Report.Mistakes++;
                step.Mistake = Mistake.None;
                plan[index] = step;
                return;
            }
            Report.Missed.Add(step.Number);
            if (++failures < style.Attempts)
            {
                int last = index;
                while (last + 1 < plan.Count && plan[last + 1].Row == step.Row) last++;
                plan.RemoveAt(index);
                plan.Insert(last, step);
                return;
            }
            if (Report.FirstMiss < 0) Report.FirstMiss = step.Number;
            Next();
            if (style.Attempts > 1) Done = true;
        }

        void Next()
        {
            failures = 0;
            Done = ++index >= plan.Count;
        }

        /// <summary>The free hold closest to the right one, or the right one when there is no other.</summary>
        int NextTo(ClimbMove move, ClimberSimulation sim)
        {
            int nearest = move.Hold;
            float best = float.MaxValue;
            for (int h = 0; h < holds.Count; h++)
            {
                if (h == move.Hold || !holds[h].IsFor(move.Limb)) continue;
                bool taken = false;
                for (int i = 0; i < 4; i++) taken |= sim.HoldOf((Limb)i) == h;
                float distance = ((Vector2)(holds[h].Position - holds[move.Hold].Position)).sqrMagnitude;
                if (taken || distance >= best) continue;
                best = distance;
                nearest = h;
            }
            return nearest;
        }

        /// <summary>The numbers of the Unity input system: nothing below 0.125, everything from 0.925.</summary>
        static Vector2 AfterDeadZone(Vector2 stick)
        {
            float length = stick.magnitude;
            return length < 0.125f ? Vector2.zero : stick / length * Mathf.Min(1f, (length - 0.125f) / 0.8f);
        }

        void Record(ClimberSimulation sim, float dt)
        {
            Report.Seconds += dt;
            Report.MaxResidual = Mathf.Max(Report.MaxResidual, sim.Residual);
            for (int i = 0; i < 4; i++)
            {
                Report.MaxUse = Mathf.Max(Report.MaxUse, sim.Use((Limb)i));
                Report.MinEnergy = Mathf.Min(Report.MinEnergy, sim.Energy((Limb)i));
            }
            Report.GraceUsed = Mathf.Max(Report.GraceUsed, sim.GraceUsed);
            Report.Slips = sim.SlipCount;
            Report.Fall = sim.Fall;
            bool lost = sim.Fall.HasValue || !sim.Tuning.canFall && sim.GraceUsed > sim.Tuning.grace;
            if (Report.FallMove < 0 && lost) Report.FallMove = index < plan.Count ? plan[index].Number : plan.Count;
        }
    }

    /// <summary>What happened during a climb.</summary>
    public sealed class VirtualPlayerReport
    {
        public int Moves, Done;
        /// <summary>First move that did not end on its hold, or -1.</summary>
        public int FirstMiss = -1;
        /// <summary>Move in which the climber fell, or would have fallen if the tuning allowed it. -1: none.</summary>
        public int FallMove = -1;
        public FallReport? Fall;
        /// <summary>How many times a limb let go on its own.</summary>
        public int Slips;
        /// <summary>Mistakes that the player made on purpose and that had an effect.</summary>
        public int Mistakes;
        /// <summary>Moves that did not work, although the player made no mistake. A move that needed more attempts is here more than once.</summary>
        public readonly List<int> Missed = new List<int>();
        /// <summary>The energy of the most tired limb at its worst moment.</summary>
        public float MinEnergy = 1f;
        public float Seconds, MaxUse, MaxResidual, GraceUsed, LongestReach;
        /// <summary>Official time from the start to the touch, or -1.</summary>
        public float RunSeconds = -1f;

        public bool ReachedTop => Done == Moves && FallMove < 0;

        public override string ToString() =>
            $"{(ReachedTop ? "góra " : FallMove >= 0 ? $"spada w {FallMove + 1}." : $"nie sięga w {FirstMiss + 1}.")}".PadRight(16) +
            $"ruch {Done,2}/{Moves,-2} {Seconds,5:F1} s   wykorzystanie {MaxUse:F2}   brak równowagi {MaxResidual:F2}   zapas łaski {GraceUsed:F2} s   energia {MinEnergy:F2}" +
            (Fall.HasValue ? $"   {Fall}" : "");
    }
}
