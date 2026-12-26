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
        /// <summary>Time of a full crouch. Who then sees no green colour takes the yellow one, or climbs on (s).</summary>
        const float FullCrouch = 0.8f;
        /// <summary>How far each habit jumps (m).</summary>
        const float WiseRise = 0.95f, LongestRise = 1.05f, LongestShift = 0.5f;
        /// <summary>What a wise player calls a good hold (BW), and how many good rows he wants above a jump to get the strength back.</summary>
        const float GoodHold = 0.6f, GoodFoothold = 1f;
        const int EasyRows = 3;
        /// <summary>Nobody waits longer than this for the strength after a fall, or this long when it does not come back (s).</summary>
        const float LongestRest = 20f, UselessRest = 3f;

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
            /// <summary>For a jump that the player makes instead of climbing the rows below it: the plan without this jump.</summary>
            public List<Planned> OnFoot;
            public readonly bool IsShortcut => OnFoot != null;
            /// <summary>Counted in the report. After a fall some moves are made again.</summary>
            public bool Counted;
        }

        readonly IReadOnlyList<HoldData> holds;
        readonly PlayerStyle style;
        readonly int[] firstHolds = new int[4];
        List<Planned> plan;
        int index, looks, failures, sinceDecision, onFoot = -1, falls = -1;
        float moveTime, settleTime, pause, resting, way, energyBefore;
        bool steering, newRow, fallen;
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
            plan = Plan(moves, this.style, holds);
            Report.Moves = moves.Count(move => move.Hold >= 0 || move.Touched.HasValue);
            Done = plan.Count == 0;
            Begin();
        }

        /// <summary>Everything random is decided here, before the start. The pace must not change who goes wrong and where.</summary>
        static List<Planned> Plan(IReadOnlyList<ClimbMove> moves, PlayerStyle style, IReadOnlyList<HoldData> holds)
        {
            const int everyLimb = 15;
            var random = new System.Random(style.Seed);
            var plan = new List<Planned>();
            for (int i = 0, row = 0, used = 0; i < moves.Count; i++)
            {
                // A row ends where a limb would move again. A rest, a touch and a jump stand alone.
                int limb = moves[i].Hold >= 0 && !moves[i].IsJump ? 1 << (int)moves[i].Limb : everyLimb;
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
            if (style.Order == MoveOrder.Mixed) LowerFirst(plan, holds);
            return plan.OrderBy(step => step.Row).ThenBy(step => step.Turn).ToList();
        }

        /// <summary>Of two hands on single holds, or of two feet, the one with the lower hold goes first. Nobody reaches past a hold to come back to it.</summary>
        static void LowerFirst(List<Planned> plan, IReadOnlyList<HoldData> holds)
        {
            for (int i = 0; i < plan.Count; i++)
                for (int k = i + 1; k < plan.Count && plan[k].Row == plan[i].Row; k++)
                {
                    Planned one = plan[i], other = plan[k];
                    if (one.Move.Limb.IsHand() != other.Move.Limb.IsHand() || one.Move.Hold < 0 || other.Move.Hold < 0) continue;
                    float higher = holds[one.Move.Hold].Position.y - holds[other.Move.Hold].Position.y;
                    if (Mathf.Abs(higher) < 0.1f || higher > 0f == one.Turn > other.Turn) continue;
                    (one.Turn, other.Turn) = (other.Turn, one.Turn);
                    (plan[i], plan[k]) = (one, other);
                }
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
            if (falls < 0)
            {
                falls = sim.FallCount;
                for (int i = 0; i < 4; i++) firstHolds[i] = sim.HoldOf((Limb)i);
            }
            if (Done || fallen || pause > 0f || !steering) return default;
            if (newRow) LookForAShortcut(sim);
            newRow = false;
            Planned step = plan[index];
            if (step.Move.IsJump) return Crouch(step.Move, sim);
            Limb limb = step.Move.Limb;
            // The aim starts at the limb only after the button is pressed.
            if (sim.ActiveLimb != limb)
            {
                aimed = step.Mistake == Mistake.WrongHold ? NextTo(step.Move, sim) : step.Move.Hold;
                target = step.Move.Touched ?? (Vector2)holds[aimed].Position;
                way = Vector2.Distance(target, sim.Tip(limb));
                return new ClimberInput { Selected = limb };
            }
            return new ClimberInput { Selected = limb, Move = Stick(sim.Aim) };
        }

        Vector2 Stick(Vector2 aim)
        {
            Vector2 stick = Vector2.ClampMagnitude((target - aim) * style.Gain, 1f);
            return style.DeadZone ? AfterDeadZone(stick) : stick;
        }

        /// <summary>Holds the button of the jump and steers between the two holds.</summary>
        ClimberInput Crouch(ClimbMove jump, ClimberSimulation sim)
        {
            target = (holds[jump.Hold].Position + holds[jump.Right].Position) / 2f;
            return new ClimberInput { Jump = true, Move = sim.JumpPhase == JumpPhase.Crouch ? Stick(sim.JumpAim) : Vector2.zero };
        }

        /// <summary>Sees what came out of the input in this time and decides what is next.</summary>
        public void Look(ClimberSimulation sim, float seconds)
        {
            if (sim.FallCount > falls) Fall(sim);
            if (Done) return;
            if (fallen)
            {
                if (sim.Phase == ClimberPhase.Holding && IsRested(sim, seconds)) GoOn(sim);
                return;
            }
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
                if (looks == 1) return;
                if (step.Move.IsJump)
                {
                    if (step.IsShortcut && moveTime > FullCrouch + style.AirTime && !IsWorthIt(sim)) StayOnTheWall();
                    if (!steering || !Jumps(step, sim)) return;
                }
                else if (!LetsGo(step, sim)) return;
                steering = false;
                Report.LongestReach = Mathf.Max(Report.LongestReach, moveTime);
                return;
            }
            settleTime += seconds;
            if (settleTime + Rounding < style.Settle || moveTime + Rounding < Mathf.Max(style.Pace, step.Move.RestSeconds)) return;
            // Whoever has fallen already takes the time to rest where the wall allows it.
            if (step.Move.RestSeconds > 0f && Report.Falls > 0 && moveTime < LongestRest && !HasStrength(sim, style.EnergyAfterFalls)) return;
            // Nobody lets go of the next hold before this one holds. The simulation gives up a hold that stays out of reach.
            // Through a real pad the released button itself needs a frame or two to get here.
            if (sim.ActiveLimb.HasValue || sim.State(step.Move.Limb) == LimbState.Placing || sim.JumpPhase != JumpPhase.None) return;
            Judge(step, sim);
            pause = style.Rest;
            Begin();
        }

        /// <summary>Nobody makes the same mistake again right after the rope has caught them.</summary>
        void Fall(ClimberSimulation sim)
        {
            falls = sim.FallCount;
            fallen = true;
            resting = energyBefore = 0f;
            Done |= falls > style.Falls;
            if (Done) return;
            Planned step = plan[index];
            step.Mistake = Mistake.None;
            plan[index] = step;
            if (step.IsShortcut) StayOnTheWall();
        }

        /// <summary>After a fall everybody sees the tired arms and shakes them out first.</summary>
        bool IsRested(ClimberSimulation sim, float seconds)
        {
            float before = resting;
            resting += seconds;
            if (resting >= LongestRest || HasStrength(sim, Report.Falls > 1 ? style.EnergyAfterFalls : style.EnergyAfterFall)) return true;
            if ((int)(before / UselessRest) == (int)(resting / UselessRest)) return false;
            // Everybody sees when waiting does not help.
            float energy = Mathf.Min(sim.Energy(Limb.LeftHand), sim.Energy(Limb.RightHand));
            bool useless = energy < energyBefore + 0.02f;
            energyBefore = energy;
            return useless;
        }

        static bool HasStrength(ClimberSimulation sim, float energy) => Mathf.Min(sim.Energy(Limb.LeftHand), sim.Energy(Limb.RightHand)) >= energy;

        /// <summary>Whoever fell in a row tries it the way it was meant, and not in the own order once more.</summary>
        void ClimbAsPlanned(int from, int to)
        {
            for (int first = from, next; first <= to && first < plan.Count; first = next)
            {
                for (next = first + 1; next < plan.Count && plan[next].Row == plan[first].Row;) next++;
                plan.Sort(first, next - first, Comparer<Planned>.Create((one, other) => one.Number.CompareTo(other.Number)));
            }
        }

        /// <summary>Back on lower holds: goes on with the move that follows them.</summary>
        void GoOn(ClimberSimulation sim)
        {
            fallen = false;
            int[] holds = (int[])firstHolds.Clone();
            int from = 0, most = -1;
            for (int i = 0; i <= index; i++)
            {
                int same = 0;
                for (int limb = 0; limb < 4; limb++)
                    if (holds[limb] == sim.HoldOf((Limb)limb)) same++;
                if (same >= most)
                {
                    most = same;
                    from = i;
                }
                ClimbMove move = plan[i].Move;
                if (move.Hold < 0) continue;
                holds[(int)move.Limb] = move.Hold;
                if (move.IsJump) holds[(int)Limb.RightHand] = move.Right;
            }
            for (int i = from; i < index; i++) Count(i, false);
            int row = from;
            while (row < index && row > 0 && plan[row].Row == plan[row - 1].Row) row++;
            ClimbAsPlanned(row, index);
            index = from;
            failures = 0;
            pause = 0f;
            Begin();
        }

        void Count(int move, bool done)
        {
            Planned step = plan[move];
            if (step.Counted != done) Report.Done += done ? 1 : -1;
            step.Counted = done;
            plan[move] = step;
        }

        void Begin()
        {
            moveTime = settleTime = 0f;
            looks = 0;
            newRow = !Done && (index == 0 || plan[index - 1].Row != plan[index].Row);
            steering = !Done && (plan[index].Move.Hold >= 0 || plan[index].Move.Touched.HasValue);
        }

        bool LetsGo(Planned step, ClimberSimulation sim)
        {
            // Until the button gets through a real pad, the aim still belongs to the limb before.
            if (step.Mistake == Mistake.EarlyRelease && sim.ActiveLimb == step.Move.Limb && Vector2.Distance(target, sim.Aim) < way * PlayerStyle.WayLeft(step.Size)) return true;
            float more = step.Mistake == Mistake.Hesitation ? PlayerStyle.Doubt(step.Size) : 0f;
            return moveTime >= style.AirTime + more && (aimed >= 0 && sim.Candidate == aimed || moveTime >= style.Limit + more);
        }

        /// <summary>The player sees the colour of the holds. In the end somebody who has no other way jumps also at a red one.</summary>
        bool Jumps(Planned step, ClimberSimulation sim)
        {
            float more = step.Mistake == Mistake.Hesitation ? PlayerStyle.Doubt(step.Size) : 0f;
            if (moveTime >= style.Limit + more) return true;
            if (sim.JumpTarget(Limb.LeftHand) != step.Move.Hold || sim.JumpTarget(Limb.RightHand) != step.Move.Right) return false;
            if (step.Mistake == Mistake.EarlyRelease && moveTime >= FullCrouch * (1f - PlayerStyle.WayLeft(step.Size))) return true;
            return moveTime >= style.AirTime + more && (sim.JumpChance == JumpChance.Sure || moveTime >= FullCrouch + more && sim.JumpChance == JumpChance.Barely);
        }

        bool IsWorthIt(ClimberSimulation sim) =>
            sim.JumpChance == JumpChance.Sure || style.Jumps == JumpHabit.Always && sim.JumpChance == JumpChance.Barely;

        /// <summary>At the start of a row: is there a higher one to jump to? The feet follow, and the rows between are left out.</summary>
        void LookForAShortcut(ClimberSimulation sim)
        {
            bool wise = style.Jumps == JumpHabit.Wisely;
            if (style.Jumps == JumpHabit.Never || plan[index].Row == onFoot) return;
            for (int i = 0; i < 4; i++)
                if (sim.State((Limb)i) != LimbState.Planted) return;
            if (wise && !(IsReady(sim, Limb.LeftHand) && IsReady(sim, Limb.RightHand))) return;

            Vector2 from = (sim.Tip(Limb.LeftHand) + sim.Tip(Limb.RightHand)) / 2f;
            int end = -1;
            ClimbMove jump = default;
            for (int first = index, next; first < plan.Count; first = next)
            {
                for (next = first + 1; next < plan.Count && plan[next].Row == plan[first].Row;) next++;
                List<Planned> row = plan.GetRange(first, next - first);
                if (row.Exists(step => step.Move.Hold < 0 || step.Move.IsJump)) break;
                int left = row.FindIndex(step => step.Move.Limb == Limb.LeftHand), right = row.FindIndex(step => step.Move.Limb == Limb.RightHand);
                if (left < 0 || right < 0) break;
                left = row[left].Move.Hold;
                right = row[right].Move.Hold;
                Vector2 way = (Vector2)(holds[left].Position + holds[right].Position) / 2f - from;
                if (way.y > (wise ? WiseRise : LongestRise)) break;
                if (first == index || Mathf.Abs(way.x) > LongestShift || wise && !IsEasyFrom(first)) continue;
                end = next;
                jump = ClimbMove.Jump(left, right);
            }
            if (end < 0) return;

            var onFootPlan = new List<Planned>(plan);
            int above = plan[end - 1].Row;
            List<Planned> feet = plan.GetRange(index, end - index).FindAll(step => step.Row == above && !step.Move.Limb.IsHand());
            Planned instead = plan[index];
            instead.Move = jump;
            instead.OnFoot = onFootPlan;
            if (instead.Mistake == Mistake.WrongHold) instead.Mistake = Mistake.None;
            Report.Moves -= end - index - 1 - feet.Count;
            plan.RemoveRange(index, end - index);
            plan.Insert(index, instead);
            plan.InsertRange(index + 1, feet);
        }

        bool IsReady(ClimberSimulation sim, Limb hand) => sim.Energy(hand) >= style.JumpEnergy && IsGood(sim.HoldOf(hand), hand);

        /// <summary>Good holds in the row of this move and in the next ones, or the end of the wall.</summary>
        bool IsEasyFrom(int move)
        {
            for (int last = plan[move].Row + EasyRows; move < plan.Count && plan[move].Row <= last; move++)
            {
                ClimbMove next = plan[move].Move;
                if (next.IsJump) return false;
                if (next.Hold >= 0 && !IsGood(next.Hold, next.Limb)) return false;
            }
            return true;
        }

        /// <summary>Strong enough for a body that hangs a little away from the wall, or stands.</summary>
        bool IsGood(int hold, Limb limb) => holds[hold].Capacity(limb) * GripQuality.Evaluate(holds[hold].DirectionFor(limb), holds[hold].Friction,
            limb.IsHand() ? new Vector3(0f, 0.57f, -0.3f) : new Vector3(0f, 0.85f, 0.3f)) >= (limb.IsHand() ? GoodHold : GoodFoothold);

        /// <summary>The jump looks too long after all. The first limb of the row ends the crouch.</summary>
        void StayOnTheWall()
        {
            List<Planned> withoutJump = plan[index].OnFoot;
            Report.Moves += withoutJump.Count - plan.Count;
            plan = withoutJump;
            onFoot = plan[index].Row;
            failures = 0;
            Begin();
        }

        /// <summary>Is the limb where it should be? If not, the player tries again, or makes the rest of the row first.</summary>
        void Judge(Planned step, ClimberSimulation sim)
        {
            ClimbMove move = step.Move;
            bool there = Holds(sim, move.Limb, move.Hold) && (!move.IsJump || Holds(sim, Limb.RightHand, move.Right));
            if (move.Hold < 0 && !move.Touched.HasValue || move.Hold >= 0 && there)
            {
                if (move.Hold >= 0) Count(index, true);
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
            if (step.IsShortcut)
            {
                StayOnTheWall();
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

        static bool Holds(ClimberSimulation sim, Limb limb, int hold) => sim.HoldOf(limb) == hold && sim.State(limb) == LimbState.Planted;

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
            Report.Jumps = sim.JumpCount;
            Report.Fall ??= sim.Fall;
            Report.Falls = sim.FallCount;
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
        /// <summary>Why the climber fell the first time.</summary>
        public FallReport? Fall;
        public int Falls;
        /// <summary>How many times a limb let go on its own.</summary>
        public int Slips;
        public int Jumps;
        /// <summary>Mistakes that the player made on purpose and that had an effect.</summary>
        public int Mistakes;
        /// <summary>Moves that did not work, although the player made no mistake. A move that needed more attempts is here more than once.</summary>
        public readonly List<int> Missed = new List<int>();
        /// <summary>The energy of the most tired limb at its worst moment.</summary>
        public float MinEnergy = 1f;
        public float Seconds, MaxUse, MaxResidual, GraceUsed, LongestReach;
        /// <summary>Official time from the start to the touch, or -1.</summary>
        public float RunSeconds = -1f;

        /// <summary>Without a fall.</summary>
        public bool ReachedTop => Done == Moves && FallMove < 0;

        public override string ToString() =>
            $"{(ReachedTop ? "góra " : Done == Moves ? $"góra, spada {Falls}x" : FallMove >= 0 ? $"spada w {FallMove + 1}." : $"nie sięga w {FirstMiss + 1}.")}".PadRight(16) +
            $"ruch {Done,2}/{Moves,-2} {Seconds,5:F1} s   wykorzystanie {MaxUse:F2}   brak równowagi {MaxResidual:F2}   zapas łaski {GraceUsed:F2} s   energia {MinEnergy:F2}{(Jumps > 0 ? $"   skoki {Jumps}" : "")}" +
            (Fall.HasValue ? $"   {Fall}" : "");
    }
}
