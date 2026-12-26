using System.Collections.Generic;
using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>Connects controls, simulation and view for one player.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class Climber : MonoBehaviour
    {
        /// <summary>The rope never lets the hips hang lower over the ground (m).</summary>
        const float LowestHang = 0.65f;
        /// <summary>How fast the belay goes after the climber (m/s).</summary>
        const float BelaySpeed = 4f;

        [SerializeField] Board[] boards;
        // Not saved in the scene: old values there would silently override the ones in code.
        readonly ClimberTuning tuning = new ClimberTuning();

        readonly SkeletonPose previous = new SkeletonPose(), current = new SkeletonPose();
        readonly Regrab regrab = new Regrab();
        int boardIndex, seenGrabs;
        float ropeLength, highest;
        ClimberRagdoll ragdoll;

        public ClimberControls Controls { get; private set; }
        public ClimberSimulation Simulation { get; private set; }
        public ClimberTuning Tuning => tuning;
        public IReadOnlyList<Board> Boards => boards;
        public int BoardIndex => boardIndex;
        public Board Board => boards[boardIndex];
        /// <summary>Pose between the last two physics steps, in wall space.</summary>
        public SkeletonPose SmoothPose { get; } = new SkeletonPose();
        /// <summary>Whether physics moves the body now, not the climber.</summary>
        public bool Falls => ragdoll.Active;
        /// <summary>Where the rope hangs, in wall space, and how hard it pulls (BW).</summary>
        public Vector3 RopeTop { get; private set; }
        public float RopePull { get; private set; }
        /// <summary>What the player should notice: trembling, swaying, a fresh grip.</summary>
        public ClimberFeedback Feedback { get; private set; }
        public FeedbackSettings FeedbackSettings { get; } = new FeedbackSettings();
        /// <summary>Increases on every restart, so that others know the simulation is a new one.</summary>
        public int Attempt { get; private set; }
        /// <summary>Referee of the main mode, which then also decides about restarts. Null on the test boards.</summary>
        public Run Run { get; set; }

        void OnEnable()
        {
            Controls = new ClimberControls();
            ragdoll = new ClimberRagdoll(gameObject.scene);
            Restart();
        }

        void OnDisable()
        {
            Controls.Dispose();
            ragdoll.Destroy();
        }

        public void Restart()
        {
            var holds = Board.ReadHolds();
            Simulation = new ClimberSimulation(holds, Board.StartIndices(), Board.Up, tuning);
            Feedback = new ClimberFeedback();
            seenGrabs = 0;
            ragdoll.Stop();
            RopePull = 0f;
            highest = ClimberRope.HighestPoint(Board);
            RopeTop = ClimberRope.Top(Simulation.Hips, Board.Up, highest);
            previous.CopyFrom(Simulation.Pose);
            current.CopyFrom(Simulation.Pose);
            SmoothPose.CopyFrom(current);
            Attempt++;
        }

        public void SelectBoard(int index)
        {
            boardIndex = (index % boards.Length + boards.Length) % boards.Length;
            Restart();
        }

        void Update()
        {
            Controls.Update();
            if (Run != null) return;
            if (Controls.NextBoardPressed) SelectBoard(boardIndex + 1);
            else if (Controls.PreviousBoardPressed) SelectBoard(boardIndex - 1);
            else if (Controls.RestartPressed) Restart();
        }

        void FixedUpdate()
        {
            previous.CopyFrom(current);
            ClimberInput input = Controls.Read();
            Simulation.Step(Run?.Filter(input) ?? input, Time.fixedDeltaTime);
            Feedback.Step(Simulation, Time.fixedDeltaTime);
            Run?.Step(Simulation, Time.fixedDeltaTime);
            if (Simulation.Phase == ClimberPhase.Falling) Fall(Time.fixedDeltaTime);
            else Climb();
            if (Simulation.GrabCount == seenGrabs) return;
            seenGrabs = Simulation.GrabCount;
            Controls.Rumble(0.07f);
        }

        /// <summary>Physics moves the body. The simulation knows only the height of the rope and the time.</summary>
        void Fall(float dt)
        {
            if (ragdoll.Active) ragdoll.Step(Board, current, dt);
            else
            {
                current.CopyFrom(Simulation.Pose);
                ragdoll.Begin(Board, previous, current, dt);
                Vector3 hips = Board.ToWorld(current.Hips);
                ropeLength = ClimberRagdoll.RopeLength(Board.ToWorld(RopeTop), hips, hips.y - Simulation.RopeStop, Mathf.Min(hips.y, LowestHang));
            }
            if (tuning.rope) RopePull = ragdoll.HangOn(Board.ToWorld(RopeTop), ropeLength);
        }

        void Climb()
        {
            if (ragdoll.Active)
            {
                regrab.Begin(current, Board.DirectionToWall(ragdoll.Velocity), Simulation.Pose, tuning.returnSeconds);
                ragdoll.Stop();
                RopePull = 0f;
            }
            if (Simulation.Phase == ClimberPhase.Returning) regrab.Show(current, Simulation.Pose, Simulation.WayBack);
            else current.CopyFrom(Simulation.Pose);
            RopeTop = Vector3.MoveTowards(RopeTop, ClimberRope.Top(Simulation.Hips, Board.Up, highest), BelaySpeed * Time.fixedDeltaTime);
        }

        void LateUpdate() =>
            SmoothPose.SetLerp(previous, current, Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
    }
}
