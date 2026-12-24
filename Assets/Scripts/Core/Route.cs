using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// Lays a wall row by row: two hands and two feet, together with the moves that climb them.
    /// What happens on the wall is decided by its own file, for example SpeedWall.
    /// </summary>
    public sealed class Route
    {
        const float FirstHands = 1.5f, HandsToFeet = 1.4f, ButtonRadius = 0.15f, FootHalfWidth = 0.2f;

        readonly List<HoldPlacement> holds = new List<HoldPlacement>();
        readonly List<ClimbMove> moves = new List<ClimbMove>();
        float center;
        bool rightFirst = true;

        /// <summary>Height of the last pair of hands.</summary>
        public float Hands { get; private set; } = FirstHands;

        public Route() => Add(HoldKind.Jug, HoldKind.Foothold, 0.25f, 0f, HandsToFeet);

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

        /// <summary>Here the model ascent stands still. A place to rest is a row like any other, so it is up to the player.</summary>
        public void Rest(float seconds) => moves.Add(ClimbMove.Rest(seconds));

        /// <param name="name">Also the name of the scene and of the saved best time.</param>
        public BoardLayout Finish(string name, string title, Vector2 button, float width = 3f)
        {
            moves.Add(ClimbMove.Touch(rightFirst ? Limb.RightHand : Limb.LeftHand, button));
            return new BoardLayout(name, title, 0f, holds, moves, width: width, finish: new FinishButton(button, ButtonRadius));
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
