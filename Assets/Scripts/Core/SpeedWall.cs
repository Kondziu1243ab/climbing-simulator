using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// The wall of the main mode: vertical, straight up, 30 m to a button. Eight parts, each with its own kind of move,
    /// so that the ascent is not one move repeated 240 times. No randomness: everybody climbs the same wall.
    /// </summary>
    public static class SpeedWall
    {
        public const float Height = 30f;
        const float FirstHands = 1.5f, HandsToFeet = 1.4f, ButtonRadius = 0.15f, ButtonAboveHands = 0.5f, FootHalfWidth = 0.2f;

        public static readonly BoardLayout Layout = Build();

        static BoardLayout Build()
        {
            var route = new Route();
            // Warm-up on jugs.
            for (int i = 0; i < 6; i++) route.Row(HoldKind.Jug, 0.45f);
            // Zigzag: the whole body travels from side to side.
            for (int i = 0; i < 9; i++) route.Row(i % 3 == 2 ? HoldKind.Jug : HoldKind.Edge, 0.4f, i / 3 % 2 == 0 ? 0.2f : -0.2f);
            route.Center(HoldKind.Jug, 0.4f);
            // Side pulls: arms wide, the holds pull inwards.
            for (int i = 0; i < 8; i++)
                if (i % 2 == 0) route.Row(HoldKind.Side, 0.4f, halfWidth: 0.5f, turn: 180f);
                else route.Row(HoldKind.Jug, 0.4f);
            // Smooth wall: nothing for the feet but friction.
            for (int i = 0; i < 10; i++) route.Row(HoldKind.Jug, 0.35f, foot: HoldKind.Smear);
            // Far reaches: first both feet, then a long pull.
            for (int i = 0; i < 6; i++) route.FarRow(HoldKind.Jug, 0.6f);
            // Small edges, with a jug to breathe on.
            for (int i = 0; i < 9; i++) route.Row(i % 3 == 2 ? HoldKind.Jug : HoldKind.SmallEdge, 0.4f, halfWidth: 0.2f);
            // Slanted edges, wide and narrow in turns.
            for (int i = 0; i < 8; i++) route.Row(HoldKind.Edge, 0.45f, halfWidth: i % 2 == 0 ? 0.4f : 0.2f, turn: 35f);
            // Sprint on jugs to the button.
            float left = Height - ButtonAboveHands - route.Hands;
            int rows = Mathf.CeilToInt(left / 0.5f);
            for (int i = 0; i < rows; i++) route.Row(HoldKind.Jug, left / rows);
            return route.Finish("Ściana na czas", new Vector2(0f, Height));
        }

        /// <summary>Adds rows of two hands and two feet together with the moves that climb them.</summary>
        sealed class Route
        {
            readonly List<HoldPlacement> holds = new List<HoldPlacement>();
            readonly List<ClimbMove> moves = new List<ClimbMove>();
            float center;
            bool rightFirst = true;

            /// <summary>Height of the last pair of hands.</summary>
            public float Hands { get; private set; } = FirstHands;

            public Route() => Add(HoldKind.Jug, HoldKind.Foothold, 0.25f, 0f, HandsToFeet);

            public void Center(HoldKind hand, float rise) => Row(hand, rise, -center);

            /// <param name="shift">How far the row moves sideways.</param>
            /// <param name="turn">Turns both hands outwards, degrees.</param>
            public void Row(HoldKind hand, float rise, float shift = 0f, float halfWidth = 0.25f, float turn = 0f,
                HoldKind foot = HoldKind.Foothold)
            {
                if (shift != 0f) rightFirst = shift > 0f;   // the side in the direction of travel goes first
                Rise(hand, foot, rise, shift, halfWidth, turn, HandsToFeet);
                if (rightFirst) Climb(Limb.RightFoot, Limb.RightHand, Limb.LeftFoot, Limb.LeftHand);
                else Climb(Limb.LeftFoot, Limb.LeftHand, Limb.RightFoot, Limb.RightHand);
                rightFirst = !rightFirst;
            }

            /// <summary>The hands are reachable only from high feet.</summary>
            public void FarRow(HoldKind hand, float rise)
            {
                Rise(hand, HoldKind.Foothold, rise, 0f, 0.25f, 0f, HandsToFeet + 0.1f);
                if (rightFirst) Climb(Limb.RightFoot, Limb.LeftFoot, Limb.RightHand, Limb.LeftHand);
                else Climb(Limb.LeftFoot, Limb.RightFoot, Limb.LeftHand, Limb.RightHand);
                rightFirst = !rightFirst;
            }

            public BoardLayout Finish(string title, Vector2 button)
            {
                moves.Add(ClimbMove.Touch(rightFirst ? Limb.RightHand : Limb.LeftHand, button));
                return new BoardLayout("SpeedWall", title, 0f, holds, moves, width: 3f, finish: new FinishButton(button, ButtonRadius));
            }

            void Rise(HoldKind hand, HoldKind foot, float rise, float shift, float halfWidth, float turn, float handsToFeet)
            {
                Hands += rise;
                center += shift;
                Add(hand, foot, halfWidth, turn, handsToFeet);
            }

            void Add(HoldKind hand, HoldKind foot, float halfWidth, float turn, float handsToFeet)
            {
                // The side hold already points right, so only the left one is turned.
                float right = hand == HoldKind.Side ? 0f : -turn;
                holds.Add(new HoldPlacement(hand, center - halfWidth, Hands, turn));
                holds.Add(new HoldPlacement(hand, center + halfWidth, Hands, right));
                float feet = FreeHeight(Hands - handsToFeet);
                holds.Add(new HoldPlacement(foot, center - FootHalfWidth, feet));
                holds.Add(new HoldPlacement(foot, center + FootHalfWidth, feet));
            }

            /// <summary>The first height from here up where the feet do not cover holds of lower rows.</summary>
            float FreeHeight(float y)
            {
                while (holds.Exists(hold => Mathf.Abs(hold.Position.y - y) < 0.15f
                    && Mathf.Abs(Mathf.Abs(hold.Position.x - center) - FootHalfWidth) < 0.14f)) y += 0.01f;
                return y;
            }

            void Climb(params Limb[] order)
            {
                foreach (Limb limb in order) moves.Add(new ClimbMove(limb, holds.Count - 4 + (int)limb));
            }
        }
    }
}
