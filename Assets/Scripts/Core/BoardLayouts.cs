using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>Hold presets from docs/analiza/02-fizyka-w-naszej-grze.md, section 4.</summary>
    public static class HoldPresets
    {
        public static HoldData Jug(float x, float y) => new HoldData
        {
            Position = new Vector3(x, y, 0f), Direction = new Vector3(0f, 1f, -0.5f), Friction = 0.9f, Capacity = 1f, ForHands = true
        };

        public static HoldData Edge(float x, float y) => new HoldData
        {
            Position = new Vector3(x, y, 0f), Direction = new Vector3(0f, 1f, -0.2f), Friction = 0.6f, Capacity = 0.74f, ForHands = true
        };

        public static HoldData SmallEdge(float x, float y) => new HoldData
        {
            Position = new Vector3(x, y, 0f), Direction = new Vector3(0f, 1f, -0.2f), Friction = 0.45f, Capacity = 0.45f, ForHands = true
        };

        public static HoldData Sloper(float x, float y) => new HoldData
        {
            Position = new Vector3(x, y, 0f), Direction = new Vector3(0f, 0.82f, 0.57f), Friction = 1f, Capacity = 0.6f, ForHands = true
        };

        public static HoldData Smear(float x, float y) => new HoldData
        {
            Position = new Vector3(x, y, 0f), Direction = Vector3.forward, Friction = 0.7f, Capacity = 0.8f, ForHands = false
        };

        public static HoldData Foothold(float x, float y) => new HoldData
        {
            Position = new Vector3(x, y, 0f), Direction = new Vector3(0f, 1f, 0.5f), Friction = 0.8f, Capacity = 1.5f, ForHands = false
        };
    }

    /// <summary>
    /// Test boards from docs/analiza/modele/test_boards.py. The scene and the tests are built from the same data.
    /// The first four holds are the start: left hand, right hand, left foot, right foot.
    /// </summary>
    public static class BoardLayouts
    {
        public static readonly int[] Start = { 0, 1, 2, 3 };
        const float FirstHand = 1.5f, FirstFoot = 0.1f, Spacing = 0.35f;

        /// <summary>P1: ladder of jugs on a vertical wall.</summary>
        public static List<HoldData> P1(int rows = 5) => Ladder(HoldPresets.Jug, HoldPresets.Foothold, rows);

        /// <summary>The same ladder with any holds. Boards P2, P3, P5, P6 and P7 differ only in holds and overhang.</summary>
        public static List<HoldData> Ladder(Func<float, float, HoldData> hand, Func<float, float, HoldData> foot, int rows = 5)
        {
            var holds = new List<HoldData>();
            for (int k = 0; k <= rows; k++)
            {
                holds.Add(hand(-0.25f, FirstHand + k * Spacing));
                holds.Add(hand(0.25f, FirstHand + k * Spacing));
                holds.Add(foot(-0.2f, FirstFoot + k * Spacing));
                holds.Add(foot(0.2f, FirstFoot + k * Spacing));
            }
            return holds;
        }

        /// <summary>P9: the far jug (index 6) is reachable only after both feet move up (indices 4 and 5).</summary>
        public static List<HoldData> P9()
        {
            var holds = P1(0);
            holds.Add(HoldPresets.Foothold(-0.2f, 0.55f));
            holds.Add(HoldPresets.Foothold(0.2f, 0.55f));
            holds.Add(HoldPresets.Jug(0.25f, 2.15f));
            return holds;
        }
    }
}
