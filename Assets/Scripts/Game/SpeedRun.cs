using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>The main mode: one climber against the clock. Starts the runs and keeps the best time.</summary>
    [DefaultExecutionOrder(-5)]     // after Climber, which reads the pad
    public sealed class SpeedRun : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        /// <summary>The button that starts again is also the one for a jump, and a jump may end a run (s).</summary>
        const float PauseAfterRun = 0.5f;
        static readonly Color Waiting = new Color(0.85f, 0.12f, 0.10f), Touched = new Color(0.2f, 0.85f, 0.35f);

        [SerializeField] Climber climber;
        [SerializeField] Renderer button;

        float over;

        public Climber Climber => climber;
        public Run Run { get; private set; }
        public FinishButton Finish { get; private set; }
        /// <summary>Best time on this wall in seconds, or 0. It stays after the game is closed.</summary>
        public float Best { get; private set; }
        /// <summary>Best time before the last finished run, or 0.</summary>
        public float PreviousBest { get; private set; }

        public string BestKey => "BestTime." + climber.Board.name;

        void OnEnable()
        {
            Finish = climber.Board.Finish.Value;
            Run = new Run(Finish);
            Run.Changed += OnChanged;
            climber.Run = Run;
            Best = PlayerPrefs.GetFloat(BestKey, 0f);
            Paint(Waiting);
        }

        void Update()
        {
            over = Run.State == RunState.Finished || climber.Simulation.Fall.HasValue ? over + Time.deltaTime : 0f;
            bool waiting = Run.State == RunState.Ready || over > PauseAfterRun;
            if (climber.Controls.RestartPressed || waiting && climber.Controls.ConfirmPressed) Begin();
        }

        public void Begin()
        {
            climber.Restart();
            Run.Begin();
        }

        void OnChanged(RunState state)
        {
            Paint(state == RunState.Finished ? Touched : Waiting);
            if (state != RunState.Finished) return;
            PreviousBest = Best;
            climber.Controls.Rumble(0.4f);
            if (Best > 0f && Run.Seconds >= Best) return;
            Best = Run.Seconds;
            PlayerPrefs.SetFloat(BestKey, Best);
            PlayerPrefs.Save();
        }

        void Paint(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            button.SetPropertyBlock(block);
        }
    }
}
