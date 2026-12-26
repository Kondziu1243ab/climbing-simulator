using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>In which order a player climbs one row.</summary>
    public enum MoveOrder { AsPlanned, FeetFirst, HandsFirst, Mixed }

    /// <summary>
    /// When a virtual player jumps over rows that can also be climbed. Wisely: rested, between good holds, only when the jump is sure,
    /// and not below a hard place, because the strength comes back slowly.
    /// Always: whenever the hands may get there. A jump that the wall asks for is made by everybody.
    /// </summary>
    public enum JumpHabit { Never, Wisely, Always }

    /// <summary>
    /// How a virtual player climbs: the hand on the stick, the pace, the order of moves and the mistakes.
    /// The default one is steady and makes no mistakes. Tests measure boards with it.
    /// </summary>
    public sealed class PlayerStyle
    {
        /// <summary>How strongly the stick answers to the distance.</summary>
        public float Gain = 12f;
        /// <summary>The stick changes only every so many steps.</summary>
        public int Reaction = 1;
        /// <summary>Adds the dead zone of a real pad. Not needed when the input goes through the input system.</summary>
        public bool DeadZone;

        /// <summary>Shortest time of one move in seconds.</summary>
        public float Pace = 1f;
        /// <summary>Wait after letting go of the button.</summary>
        public float Settle = 0.2f;
        /// <summary>Keeps the button down at least this long. People are slower than the default.</summary>
        public float AirTime;
        /// <summary>Thinks this long before the next move.</summary>
        public float Rest;
        /// <summary>Gives up a hold that was not reached in this time.</summary>
        public float Limit = 2f;
        /// <summary>
        /// How many times a move is tried. With one the player goes on after a miss, so that a board can be measured to its end.
        /// With more a missed move waits for the rest of its row, and the climb ends where nothing helps.
        /// </summary>
        public int Attempts = 1;

        /// <summary>How many falls this player accepts. After one more the climb is over. With 0 a climb measures the wall and not the rope.</summary>
        public int Falls;
        /// <summary>After the first fall this player rests until both hands have this much energy, after the next ones until they have the other much.</summary>
        public float EnergyAfterFall = 0.5f, EnergyAfterFalls = 0.9f;

        public JumpHabit Jumps;
        /// <summary>A wise player jumps only with this much energy in both hands.</summary>
        public float JumpEnergy = 0.85f;
        public MoveOrder Order;
        /// <summary>Decides about the mixed order and about mistakes. The same number always gives the same climb.</summary>
        public int Seed;
        /// <summary>Chance of one move, from 0 to 1: the limb goes to the hold next to the right one.</summary>
        public float WrongHold;
        /// <summary>Chance of one move: the button goes up before the limb is there.</summary>
        public float EarlyRelease;
        /// <summary>Chance of one move: the limb hangs in the air, because the player is not sure.</summary>
        public float Hesitation;

        /// <summary>Part of the way that a hand has left when it lets go too early.</summary>
        internal static float WayLeft(float size) => Mathf.Lerp(0.35f, 0.8f, size);

        /// <summary>Seconds of a hesitation.</summary>
        internal static float Doubt(float size) => Mathf.Lerp(0.5f, 1.5f, size);

        /// <summary>
        /// Eight people with a pad. They push the stick harder or softer, think for a while and correct their aim only every few steps.
        /// </summary>
        public static readonly IReadOnlyList<PlayerStyle> People = new[]
        {
            Person(5f, 3, 0.3f), Person(5f, 3, 0.4f, 0.1f), Person(5f, 3, 0.3f, 0.3f), Person(8f, 2, 0.3f),
            Person(20f, 2, 0.3f), Person(20f, 2, 0.2f), Person(3f, 3, 0.3f), Person(5f, 3, 0.6f, 0.3f)
        };

        /// <summary>The same people when they go wrong, each with an own order of moves. The chances are a guess: nobody has measured players yet.</summary>
        public static readonly IReadOnlyList<PlayerStyle> PeopleWithMistakes = People.Select((person, i) => person.With(style =>
        {
            style.Order = (MoveOrder)(i % 4);
            style.Seed = i + 1;
            style.WrongHold = 0.03f;
            style.EarlyRelease = 0.05f;
            style.Hesitation = 0.1f;
        })).ToArray();

        /// <summary>A copy with something changed.</summary>
        public PlayerStyle With(Action<PlayerStyle> change)
        {
            var copy = (PlayerStyle)MemberwiseClone();
            change(copy);
            return copy;
        }

        static PlayerStyle Person(float gain, int reaction, float airTime, float rest = 0f) => new PlayerStyle
        {
            Gain = gain, Reaction = reaction, AirTime = airTime, Rest = rest, DeadZone = true, Pace = 0f, Settle = 0f, Limit = 3f, Attempts = 4
        };
    }
}
