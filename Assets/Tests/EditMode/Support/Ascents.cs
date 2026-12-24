using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>How fast the steady player climbs.</summary>
    sealed class Tempo
    {
        public readonly string Name;
        public readonly PlayerStyle Style;
        public readonly int ExtraSteps;

        Tempo(string name, float pace, float airTime, int extraSteps = 0)
        {
            Name = name;
            Style = new PlayerStyle { Pace = pace, AirTime = airTime };
            ExtraSteps = extraSteps;
        }

        /// <summary>One second per move, as in test_boards.py.</summary>
        public static readonly Tempo Calm = new Tempo("spokojnie", 1f, 0f);
        /// <summary>A lucky moment of the start must not decide the outcome.</summary>
        public static readonly Tempo LaterStart = new Tempo("krok później", 1f, 0f, 1);
        public static readonly Tempo Quick = new Tempo("szybko", 0.6f, 0f);
        /// <summary>A person needs up to a second to find the hold. Calm lets go at once and hides hard moves.</summary>
        public static readonly Tempo SlowHand = new Tempo("sekunda w powietrzu", 1f, 1f);
        /// <summary>No rest between the moves, with the hand in the air for as long as the name says.</summary>
        public static readonly Tempo FastRace = new Tempo("wyścig 0,3 s", 0f, 0.3f), Race = new Tempo("wyścig 0,6 s", 0f, 0.6f),
            SlowRace = new Tempo("wyścig 1 s", 0f, 1f);
    }

    /// <summary>
    /// Every board is climbed once per tempo, rested or with the fatigue of the game, and all tests read the same record. A climb is the slowest thing in the tests:
    /// do not start another one, add what you want to know to Ascent.
    /// </summary>
    static class Ascents
    {
        static readonly ConcurrentDictionary<(string, Tempo, bool), Lazy<Ascent>> Records = new ConcurrentDictionary<(string, Tempo, bool), Lazy<Ascent>>();

        /// <summary>Without fatigue: what the holds, the board and the body can do.</summary>
        public static Ascent Get(string board, Tempo tempo) => Get(board, tempo, false);

        /// <summary>As in the game.</summary>
        public static Ascent Tired(string board, Tempo tempo) => Get(board, tempo, true);

        static Ascent Get(string board, Tempo tempo, bool tired) => Records.GetOrAdd((board, tempo, tired),
            key => new Lazy<Ascent>(() => new Ascent(Boards.First(layout => layout.Name == board), tempo, tired))).Value;

        static IEnumerable<BoardLayout> Boards => BoardLayouts.All.Concat(HoldLab.Boards).Concat(Walls.All);

        /// <summary>Climbs in parallel what a group of tests is going to need.</summary>
        public static void Prepare(IEnumerable<string> boards, params Tempo[] tempos) => Prepare(boards, false, tempos);

        public static void Prepare(IEnumerable<string> boards, bool tired, params Tempo[] tempos) =>
            Parallel.ForEach(from board in boards from tempo in tempos select (board, tempo), new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
                climb => Get(climb.board, climb.tempo, tired));
    }

    /// <summary>One recorded climb of a whole board.</summary>
    sealed class Ascent
    {
        /// <summary>A slow throw of an elbow to the other side takes about this many steps.</summary>
        const int Window = 25;

        public readonly VirtualPlayerReport Report;
        /// <summary>The first moment when the body was not whole, or null.</summary>
        public string Damage { get; private set; }
        /// <summary>The first moment when an elbow or a knee was out of its limits, or null.</summary>
        public string BadJoint { get; private set; }
        /// <summary>The largest way of an elbow or a knee in one step, without what the shoulder and the hand moved.</summary>
        public float JointJump { get; private set; }
        public string JumpAt { get; private set; }
        /// <summary>How many times an elbow went to the other side although the hand did not go that far.</summary>
        public int ElbowThrows { get; private set; }
        /// <summary>Seconds with an elbow over the chest: further in than its shoulder and its wrist, or higher than both of them.</summary>
        public float ElbowAcross { get; private set; }
        public float ElbowToTorso { get; private set; } = 1f;
        public bool HandsCrossed { get; private set; }
        /// <summary>The furthest the hips went from the middle of the board.</summary>
        public float Sideways { get; private set; }
        /// <summary>Accelerations of the body that no hold explains, and all of them, in body weights (RMS).</summary>
        public float Levitation { get; private set; }
        public float Moved { get; private set; }
        public float RestUse { get; private set; }
        public float HandUse { get; private set; }
        /// <summary>
        /// Knee of the leg that carries more, at every moment when a hand takes a good hold and the feet stand on good holds.
        /// The median tells whether the legs push the body up or the climber walks crouched, like a spider.
        /// </summary>
        public float KneeAtGrab => grabKnees.Count == 0 ? 0f : grabKnees.OrderBy(angle => angle).ElementAt(grabKnees.Count / 2);
        /// <summary>Part of the time in which any limb trembles.</summary>
        public float Trembling { get; }
        public Vector3 StartHips { get; private set; }
        /// <summary>Hips two seconds after the last move.</summary>
        public Vector3 RestedHips { get; }
        /// <summary>The same climb gives the same number, down to the last bit of every step.</summary>
        public ulong Fingerprint { get; private set; } = 14695981039346656037UL;

        readonly List<HoldData> holds;
        readonly SkeletonPose last = new SkeletonPose();
        readonly Vector3[,] elbows = new Vector3[2, Window], hands = new Vector3[2, Window];
        readonly int[] quiet = new int[2];
        readonly List<float> grabKnees = new List<float>();
        Vector3 velocity;
        double unexplained, moved, handUse;
        readonly ClimberFeedback feedback = new ClimberFeedback();
        int steps, grabs, trembling;

        public Ascent(BoardLayout board, Tempo tempo, bool tired = false)
        {
            holds = board.Data();
            ClimberSimulation climber = null;
            Report = VirtualPlayer.Climb(board, tempo.Style, new ClimberTuning { fatigue = tired, canFall = tired }, extraSteps: tempo.ExtraSteps, watch: sim =>
            {
                if (climber == null) Begin(climber = sim);
                else Watch(sim);
            });
            Levitation = (float)Math.Sqrt(unexplained / steps);
            Moved = (float)Math.Sqrt(moved / steps);
            HandUse = (float)(handUse / steps);
            Trembling = (float)trembling / steps;
            RestedHips = climber.Wait(2f).Hips;
        }

        void Begin(ClimberSimulation sim)
        {
            StartHips = sim.Hips;
            velocity = sim.Velocity;
            last.CopyFrom(sim.Pose);
            grabs = sim.GrabCount;
            for (int i = 0; i < 4; i++) RestUse = Mathf.Max(RestUse, sim.Use((Limb)i));
        }

        void Watch(ClimberSimulation sim)
        {
            Damage ??= At(sim.Damage(holds));
            BadJoint ??= At(sim.BadJoint());
            WatchJoints(sim.Pose);
            for (Limb hand = Limb.LeftHand; hand <= Limb.RightHand; hand++) if (IsAcross(sim, hand)) ElbowAcross += TestClimb.Dt;
            WatchLegs(sim);
            Sideways = Mathf.Max(Sideways, Mathf.Abs(sim.Hips.x));
            handUse += sim.HandUse();
            feedback.Step(sim, TestClimb.Dt);
            if (Enumerable.Range(0, 4).Any(i => feedback.Tremble((Limb)i) > 0f)) trembling++;

            Vector3 acceleration = (sim.Velocity - velocity) / TestClimb.Dt / 9.81f, forces = Vector3.zero;
            velocity = sim.Velocity;
            for (int i = 0; i < 4; i++)
            {
                forces += sim.Force((Limb)i);
                Mix(sim.Use((Limb)i));
                Mix(sim.Pose.Middle[i].x);
            }
            unexplained += (acceleration + sim.Up - forces).sqrMagnitude;
            moved += acceleration.sqrMagnitude;
            Mix(sim.Hips.x);
            Mix(sim.Hips.y);
            Mix(sim.Hips.z);
            steps++;
        }

        void WatchJoints(SkeletonPose pose)
        {
            for (int i = 0; i < 4; i++)
            {
                float carried = Mathf.Max(Vector3.Distance(pose.Root[i], last.Root[i]), Vector3.Distance(pose.Tip[i], last.Tip[i]));
                float jump = Vector3.Distance(pose.Middle[i], last.Middle[i]) - carried;
                if (jump <= JointJump) continue;
                JointJump = jump;
                JumpAt = At($"{(Limb)i}");
            }
            for (int i = 0; i < 2; i++)
            {
                ElbowToTorso = Mathf.Min(ElbowToTorso, TestClimb.DistanceToSegment(pose.Middle[i], pose.Hips, pose.Neck));
                Vector3 elbow = pose.Middle[i] - pose.Root[i], hand = pose.Tip[i] - pose.Root[i];
                int slot = steps % Window;
                if (steps >= Window && --quiet[i] < 0
                    && Vector3.Distance(elbow, elbows[i, slot]) - Vector3.Distance(hand, hands[i, slot]) > 0.18f)
                {
                    ElbowThrows++;
                    quiet[i] = Window;
                }
                elbows[i, slot] = elbow;
                hands[i, slot] = hand;
            }
            HandsCrossed |= pose.Tip[0].x >= pose.Tip[1].x;
            last.CopyFrom(pose);
        }

        static bool IsAcross(ClimberSimulation sim, Limb hand)
        {
            if (sim.State(hand) == LimbState.Free) return false;
            SkeletonPose pose = sim.Pose;
            int i = (int)hand;
            Vector3 outwards = Vector3.Cross(pose.Facing, Vector3.up).normalized * hand.Side();
            Vector3 elbow = pose.Middle[i] - pose.Root[i], wrist = pose.End[i] - pose.Root[i];
            float out1 = Vector3.Dot(elbow, outwards), out2 = Vector3.Dot(wrist, outwards);
            return out1 < Mathf.Min(0f, out2) - 0.03f || out1 < -0.05f && elbow.y > Mathf.Max(0.05f, wrist.y);
        }

        void WatchLegs(ClimberSimulation sim)
        {
            if (sim.GrabCount == grabs) return;
            grabs = sim.GrabCount;
            if (!sim.LastGrabbed.IsHand() || !IsGood(sim, sim.LastGrabbed) || !IsGood(sim, Limb.LeftFoot) || !IsGood(sim, Limb.RightFoot)) return;
            bool leftCarries = sim.Force(Limb.LeftFoot).sqrMagnitude > sim.Force(Limb.RightFoot).sqrMagnitude;
            grabKnees.Add(sim.Bend(leftCarries ? Limb.LeftFoot : Limb.RightFoot));
        }

        // Jugs and large footholds: the strongest ones, on which nothing holds the body down.
        bool IsGood(ClimberSimulation sim, Limb limb) =>
            sim.State(limb) == LimbState.Planted && holds[sim.HoldOf(limb)].Capacity(limb) >= (limb.IsHand() ? 1f : 1.5f);

        string At(string what) => what == null ? null : $"{what} at {steps * TestClimb.Dt:F2} s";

        void Mix(float value) => Fingerprint = unchecked((Fingerprint ^ (uint)BitConverter.SingleToInt32Bits(value)) * 1099511628211UL);

        public override string ToString() => $"{Report}   staw {JointJump * 100f:F1} cm ({JumpAt})   przerzuty {ElbowThrows}   łokieć przed klatką {ElbowAcross:F1} s   łokieć–tułów {ElbowToTorso:F2}   " +
            $"lewitacja {Levitation:F3}   ręce {HandUse:F2}   kolano przy chwycie {KneeAtGrab:F0}°{(HandsCrossed ? "   ręce skrzyżowane" : "")}{(Damage == null ? "" : $"   USZKODZENIE: {Damage}")}{(BadJoint == null ? "" : $"   STAW: {BadJoint}")}";
    }
}
