using System.Collections.Generic;
using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>Connects controls, simulation and view for one player.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class Climber : MonoBehaviour
    {
        [SerializeField] Board[] boards;
        // Not saved in the scene: old values there would silently override the ones in code.
        readonly ClimberTuning tuning = new ClimberTuning();

        readonly SkeletonPose previous = new SkeletonPose(), current = new SkeletonPose();
        int boardIndex, seenGrabs;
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
            if (ragdoll.Active) ragdoll.Step(Board, current, Time.fixedDeltaTime);
            else
            {
                current.CopyFrom(Simulation.Pose);
                if (Simulation.Phase == ClimberPhase.Falling) ragdoll.Begin(Board, previous, current, Time.fixedDeltaTime);
            }
            if (Simulation.GrabCount == seenGrabs) return;
            seenGrabs = Simulation.GrabCount;
            Controls.Rumble(0.07f);
        }

        void LateUpdate() =>
            SmoothPose.SetLerp(previous, current, Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
    }
}
