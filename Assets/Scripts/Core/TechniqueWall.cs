using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// One wall and three ways to climb it. The hands take the same holds every time, only the feet go somewhere else, so whatever
    /// differs at the top is the price of the technique. For tests and films, not for the game.
    /// </summary>
    public static class TechniqueWall
    {
        /// <summary>How far below the next hold of a hand the foot of the same side goes first: on almost straight legs, or in a crouch.</summary>
        public const float Standing = 1.55f, Crouching = 1f;
        const float HandStep = 0.36f, FootStep = 0.18f, FirstHand = 1.5f, FirstFoot = 0.1f, HandAside = 0.28f, FootAside = 0.14f;
        /// <summary>Every sixth hold is a jug, so that there is something to rest on.</summary>
        const int Jugs = 6;

        /// <summary>Stands up on one leg, then takes the next hold.</summary>
        public static BoardLayout Good(int hands = 56, HoldKind kind = HoldKind.Edge) => Build("dobra technika", hands, kind, _ => Standing);

        /// <summary>Climbs like a spider: the feet close below the hands, the legs always bent.</summary>
        public static BoardLayout Spider(int hands = 56, HoldKind kind = HoldKind.Edge) => Build("pająk", hands, kind, _ => Crouching);

        /// <summary>A spider that remembers its legs at some point.</summary>
        public static BoardLayout Corrected(int from, int hands = 56, HoldKind kind = HoldKind.Edge) =>
            Build("pająk, potem dobra technika", hands, kind, hand => hand < from ? Crouching : Standing);

        static BoardLayout Build(string title, int hands, HoldKind kind, Func<int, float> below)
        {
            var holds = new List<HoldPlacement> { new HoldPlacement(HoldKind.Jug, -HandAside, FirstHand), new HoldPlacement(HoldKind.Jug, HandAside, FirstHand) };
            for (int i = 0; i < hands; i++)
                holds.Add(new HoldPlacement(i % Jugs == Jugs - 1 ? HoldKind.Jug : kind, i % 2 == 0 ? HandAside : -HandAside, FirstHand + (i + 1) * HandStep));
            int feet = holds.Count, rows = Mathf.RoundToInt(hands * HandStep / FootStep) + 1;
            for (int row = 0; row < rows; row++)
                foreach (float side in new[] { -FootAside, FootAside }) holds.Add(new HoldPlacement(HoldKind.Foothold, side, FirstFoot + row * FootStep));

            var moves = new List<ClimbMove>();
            var stands = new int[2];
            for (int i = 0; i < hands; i++)
            {
                int side = 1 - i % 2;       // the right hand goes first
                float foot = FirstHand + (i + 1) * HandStep - below(i);
                int row = Mathf.Min(rows - 1, Mathf.FloorToInt((foot - FirstFoot) / FootStep + 0.001f));
                if (row > stands[side])
                {
                    stands[side] = row;
                    moves.Add(new ClimbMove((Limb)(2 + side), feet + 2 * row + side));
                }
                moves.Add(new ClimbMove((Limb)side, 2 + i));
            }
            return new BoardLayout("Technique", title, 0f, holds, moves, start: new[] { 0, 1, feet, feet + 1 });
        }
    }
}
