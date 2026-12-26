using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// The way back to the wall after a fall. It remembers every set of four holds on which the climber stood well. The place of the comeback is known
    /// in the moment of the fall and its time is always the same, so the picture of the fall, which physics moves, decides nothing.
    /// </summary>
    sealed class Comeback
    {
        /// <summary>
        /// The body loses at least this much height, counted from the last holds and not from the highest point of a missed jump (m).
        /// On the holds the hips still find a better place, up to 0.2 m higher, so a metre is left.
        /// </summary>
        const float LeastDrop = 1.2f;
        /// <summary>The rope stops the body at most this far below the place of the fall, and never with the hips lower than this over the ground (m).</summary>
        const float LongestDrop = 2f, OverTheGround = 0.65f;
        /// <summary>Missing balance of a body that stands well. In tolerances.</summary>
        const float Well = 0.5f;
        /// <summary>The limbs rest when their load is this far below the critical one. Closer, and the strength comes back too slowly to wait for it.</summary>
        const float RestingLoad = 0.9f;

        /// <summary>Four limbs on their holds, and the best place of the hips there.</summary>
        sealed class Stand
        {
            public readonly int[] Holds = new int[4];
            public Vector3 Hips;
            public float Strain, Load;
        }

        readonly ClimberBody body;
        readonly Balance balance;
        readonly Stand start;
        readonly List<Stand> stands = new List<Stand>();
        Stand next;
        float seconds;

        /// <summary>Height over the ground at which the hips hang on the rope.</summary>
        public float Stop { get; private set; }

        public Comeback(ClimberBody body, Balance balance)
        {
            this.body = body;
            this.balance = balance;
            start = Now();
        }

        /// <summary>Call after every step in which the climber holds on.</summary>
        public void Remember()
        {
            float well = Well * body.Tuning.residualTolerance;
            if (body.PlantedMask != 0b1111 || balance.Residual > well || balance.StillResidual > well) return;
            Stand last = stands.Count > 0 ? stands[stands.Count - 1] : null;
            if (last == null || !IsOn(last)) stands.Add(Now());
            else if (balance.StillStrain < last.Strain)
            {
                last.Hips = body.Hips;
                last.Strain = balance.StillStrain;
                last.Load = balance.StillLoad;
            }
        }

        Stand Now()
        {
            var stand = new Stand { Hips = body.Hips, Strain = balance.StillStrain, Load = balance.StillLoad };
            for (int i = 0; i < 4; i++) stand.Holds[i] = body.Limbs[i].Hold;
            return stand;
        }

        bool IsOn(Stand stand)
        {
            for (int i = 0; i < 4; i++)
                if (stand.Holds[i] != body.Limbs[i].Hold) return false;
            return true;
        }

        /// <summary>
        /// The climber has just let go. Chooses the last good holds that are low enough and on which all limbs can rest, or the start.
        /// A tired climber on holds that tire even more would only fall again. When there is no rest in the length of the rope, the easiest holds have to do.
        /// </summary>
        public void Begin()
        {
            seconds = 0f;
            float from = Height(body.Hips), highest = from;
            if (stands.Count > 0) highest = Mathf.Min(highest, Height(stands[stands.Count - 1].Hips));
            // What is higher is forgotten: the next fall has to cost height as well.
            while (stands.Count > 0 && Height(stands[stands.Count - 1].Hips) > highest - LeastDrop) stands.RemoveAt(stands.Count - 1);
            float resting = RestingLoad * body.Tuning.criticalLoad;
            int chosen = stands.Count - 1;
            for (int i = chosen; i >= 0 && Height(stands[i].Hips) > highest - LongestDrop && stands[chosen].Load > resting; i--)
                if (stands[i].Load < stands[chosen].Load) chosen = i;
            if (chosen >= 0) stands.RemoveRange(chosen + 1, stands.Count - chosen - 1);
            next = chosen >= 0 ? stands[chosen] : start;
            Stop = Mathf.Clamp(Height(next.Hips), from - LongestDrop, from - LeastDrop);
            Stop = Mathf.Min(from, Mathf.Max(Stop, OverTheGround));
        }

        float Height(Vector3 hips) => Vector3.Dot(hips, body.Up);

        /// <summary>Counts the time of the fall or of the way back. True at its end.</summary>
        public bool IsOver(float limit, float dt)
        {
            seconds += dt;
            if (seconds < limit - dt / 2f) return false;
            seconds = 0f;
            return true;
        }

        public float Part(float limit) => Mathf.Clamp01(seconds / limit);

        /// <summary>All limbs are on the holds again, with enough strength to go on.</summary>
        public void StandThere()
        {
            body.Hips = next.Hips;
            body.StandOn(next.Holds);
            foreach (LimbData limb in body.Limbs) limb.Energy = Mathf.Max(limb.Energy, body.Tuning.energyAfterFall);
        }
    }
}
