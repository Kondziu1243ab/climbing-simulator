using System;
using UnityEngine;

namespace ClimbingSim.Core
{
    public enum RunState { Ready, Countdown, Running, Finished }

    /// <summary>The last element of the wall. Touching it with a hand stops the clock, no grip needed.</summary>
    public readonly struct FinishButton
    {
        public readonly Vector2 Position;
        public readonly float Radius;

        public FinishButton(Vector2 position, float radius)
        {
            Position = position;
            Radius = radius;
        }

        public bool IsTouchedBy(Vector3 hand) =>
            hand.z <= ClimberBody.Hover + ClimberBody.HandLift + 0.01f && ((Vector2)hand - Position).sqrMagnitude <= Radius * Radius;
    }

    /// <summary>
    /// Referee of one ascent: countdown, clock and finish. The only owner of this state, everyone else reads it or listens to Changed.
    /// Call Filter before every step of the simulation and Step after it.
    /// </summary>
    public sealed class Run
    {
        public const float CountdownSeconds = 3f;

        readonly FinishButton finish;
        int steps;
        Limb touchedBy;

        public RunState State { get; private set; } = RunState.Ready;
        public event Action<RunState> Changed;
        /// <summary>Time of the ascent. Counted in physics steps, so a slow computer does not change the result.</summary>
        public float Seconds { get; private set; }
        /// <summary>Seconds left to the start.</summary>
        public float Countdown { get; private set; } = CountdownSeconds;

        public Run(FinishButton finish) => this.finish = finish;

        /// <summary>Starts the countdown, also in the middle of an ascent. The simulation has to be a new one.</summary>
        public void Begin()
        {
            steps = 0;
            Seconds = 0f;
            Countdown = CountdownSeconds;
            Set(RunState.Countdown);
        }

        /// <summary>Input that reaches the climber: nothing before the start, so nobody can start too early.</summary>
        public ClimberInput Filter(in ClimberInput input) => State switch
        {
            RunState.Running => input,
            RunState.Finished => new ClimberInput { Selected = touchedBy },     // the hand stays on the button
            _ => default
        };

        public void Step(ClimberSimulation climber, float dt)
        {
            if (State == RunState.Countdown)
            {
                Countdown = Mathf.Max(0f, CountdownSeconds - ++steps * dt);
                if (Countdown > dt / 2f) return;
                steps = 0;
                Set(RunState.Running);
            }
            else if (State == RunState.Running)
            {
                Seconds = ++steps * dt;
                if (climber.Phase == ClimberPhase.Falling) return;      // a body that falls past the button has not climbed there
                for (Limb hand = Limb.LeftHand; hand <= Limb.RightHand; hand++)
                {
                    if (!finish.IsTouchedBy(climber.Tip(hand))) continue;
                    touchedBy = hand;
                    Set(RunState.Finished);
                    return;
                }
            }
        }

        void Set(RunState state)
        {
            State = state;
            Changed?.Invoke(state);
        }

        /// <summary>For the player, in Polish notation: 2:41,38.</summary>
        public static string Format(float seconds)
        {
            int hundredths = Mathf.RoundToInt(seconds * 100f);
            return $"{hundredths / 6000}:{hundredths / 100 % 60:00},{hundredths % 100:00}";
        }
    }
}
