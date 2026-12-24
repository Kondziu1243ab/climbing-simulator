using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// Lays a wall from the bottom up, together with the moves that climb it: rows of two hands and two feet, single holds for hand after hand,
    /// gaps to jump over and forks with two ways. What happens on the wall is decided by its own file, for example SpeedWall.
    /// </summary>
    public sealed class Route
    {
        const float FirstHands = 1.5f, HandsToFeet = 1.4f, ButtonRadius = 0.15f, FootHalfWidth = 0.2f;
        /// <summary>Single holds: a foot steps up when it is left further than this below the next hand, always by one step (m).</summary>
        const float FeetBelow = 1.3f, FootStep = 0.35f;
        /// <summary>Above a gap the feet are higher than usual. Lower ones could be reached from below, and nobody would have to jump.</summary>
        const float FeetAboveGap = 0.2f;

        readonly List<HoldPlacement> holds = new List<HoldPlacement>();
        /// <summary>The moves of the easy way and of the bold one. They differ only in the forks.</summary>
        readonly List<ClimbMove> moves = new List<ClimbMove>(), bold = new List<ClimbMove>();
        bool onEasy = true, onBold = true;
        /// <summary>Where the hands and the feet are now.</summary>
        float center, leftHand, rightHand, feet;
        bool rightFirst = true, rightFootFirst = true;
        /// <summary>After single holds one hand is lower than the other one.</summary>
        bool uneven;

        /// <summary>Height of the last pair of hands.</summary>
        public float Hands { get; private set; } = FirstHands;

        public Route() => Add(HoldKind.Jug, HoldKind.Foothold, 0.25f, 0f, HandsToFeet);

        /// <param name="shift">How far the row moves sideways.</param>
        /// <param name="turn">Turns both hands outwards, degrees.</param>
        public void Row(HoldKind hand, float rise, float shift = 0f, float halfWidth = 0.25f, float turn = 0f,
            HoldKind foot = HoldKind.Foothold)
        {
            if (shift != 0f && !uneven) rightFirst = shift > 0f;   // the side in the direction of travel goes first
            // The body still hangs low then. With a foot next to the hip the knee would flip to the other side.
            Rise(hand, foot, rise, shift, halfWidth, turn, uneven ? HandsToFeet + 0.1f : HandsToFeet);
            // The lower hand has a long way, so it needs both feet high.
            if (uneven && rightFirst) Climb(Limb.RightFoot, Limb.LeftFoot, Limb.RightHand, Limb.LeftHand);
            else if (uneven) Climb(Limb.LeftFoot, Limb.RightFoot, Limb.LeftHand, Limb.RightHand);
            else if (rightFirst) Climb(Limb.RightFoot, Limb.RightHand, Limb.LeftFoot, Limb.LeftHand);
            else Climb(Limb.LeftFoot, Limb.LeftHand, Limb.RightFoot, Limb.RightHand);
            rightFirst = !rightFirst;
            uneven = false;
        }

        /// <summary>The hands are reachable only from high feet.</summary>
        public void FarRow(HoldKind hand, float rise)
        {
            Rise(hand, HoldKind.Foothold, rise, 0f, 0.25f, 0f, HandsToFeet + 0.1f);
            if (rightFirst) Climb(Limb.RightFoot, Limb.LeftFoot, Limb.RightHand, Limb.LeftHand);
            else Climb(Limb.LeftFoot, Limb.RightFoot, Limb.LeftHand, Limb.RightHand);
            rightFirst = !rightFirst;
        }

        /// <summary>One hold for the next hand. The hands go in turns, and the feet follow on their own footholds.</summary>
        /// <param name="middle">Where the body goes, measured from the middle of the wall. The hold lies on the side of its hand, so the arms never cross.</param>
        public void One(HoldKind hand, float middle, float rise, float halfWidth = 0.2f, float turn = 0f, HoldKind foot = HoldKind.Foothold)
        {
            Hands += rise;
            while (feet + FootStep <= Hands - FeetBelow + 1e-4f)
            {
                feet += FootStep;
                // Under the body, which is already on its way to the new hold.
                center = ((leftHand + rightHand) / 2f + middle) / 2f;
                float side = rightFootFirst ? FootHalfWidth : -FootHalfWidth;
                Place(foot, center + side, FreeHeight(feet, center + side));
                Do(new ClimbMove(rightFootFirst ? Limb.RightFoot : Limb.LeftFoot, holds.Count - 1));
                rightFootFirst = !rightFootFirst;
            }
            if (rightFirst) Place(hand, rightHand = middle + halfWidth, Hands, turn);
            else Place(hand, leftHand = middle - halfWidth, Hands, turn);
            Do(new ClimbMove(rightFirst ? Limb.RightHand : Limb.LeftHand, holds.Count - 1));
            center = middle;
            rightFirst = !rightFirst;
            uneven = true;
        }

        /// <summary>A gap that can only be jumped over. Below it belongs a row, so that both hands start from good holds.</summary>
        public void Gap(HoldKind hand, float rise, float shift = 0f, float halfWidth = 0.25f)
        {
            Rise(hand, HoldKind.Foothold, rise, shift, halfWidth, 0f, HandsToFeet - FeetAboveGap);
            int row = holds.Count - 4;
            Do(ClimbMove.Jump(row, row + 1));
            Climb(Limb.RightFoot, Limb.LeftFoot);
            uneven = false;
        }

        /// <summary>Two ways from the same row to the same height, both with a single hold of the same hand at the end. Right after them belongs a row, where they meet.</summary>
        public void Fork(Action easyWay, Action boldWay)
        {
            var (hands, middle, left, right, low, first, foot, wasUneven) = (Hands, center, leftHand, rightHand, feet, rightFirst, rightFootFirst, uneven);
            onBold = false;
            easyWay();
            var end = (Mathf.Round(Hands * 100f), rightFirst, uneven);
            (onEasy, onBold) = (false, true);
            (Hands, center, leftHand, rightHand, feet, rightFirst, rightFootFirst, uneven) = (hands, middle, left, right, low, first, foot, wasUneven);
            boldWay();
            onEasy = true;
            if (end != (Mathf.Round(Hands * 100f), rightFirst, uneven))
                throw new InvalidOperationException($"the ways do not meet: {end} and {(Mathf.Round(Hands * 100f), rightFirst, uneven)}");
            center = 0f;
        }

        /// <summary>Here the model ascent stands still. A place to rest is a row like any other, so it is up to the player.</summary>
        public void Rest(float seconds) => Do(ClimbMove.Rest(seconds));

        /// <param name="name">Also the name of the scene and of the saved best time.</param>
        public BoardLayout Finish(string name, string title, Vector2 button, float width = 3f)
        {
            Do(ClimbMove.Touch(rightFirst ? Limb.RightHand : Limb.LeftHand, button));
            return new BoardLayout(name, title, 0f, holds, moves, width: width, finish: new FinishButton(button, ButtonRadius),
                boldMoves: moves.SequenceEqual(bold) ? null : bold);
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
            Place(hand, leftHand = center - halfWidth, Hands, turn);
            Place(hand, rightHand = center + halfWidth, Hands, right);
            feet = FreeHeight(Hands - handsToFeet, center - FootHalfWidth, center + FootHalfWidth);
            Place(foot, center - FootHalfWidth, feet);
            Place(foot, center + FootHalfWidth, feet);
        }

        void Place(HoldKind kind, float x, float y, float turn = 0f) => holds.Add(new HoldPlacement(kind, x, y, turn));

        /// <summary>The first height from here up where the feet do not cover holds of lower rows.</summary>
        float FreeHeight(float y, params float[] places)
        {
            while (holds.Exists(hold => Mathf.Abs(hold.Position.y - y) < 0.15f && places.Any(x => Mathf.Abs(hold.Position.x - x) < 0.14f))) y += 0.01f;
            return y;
        }

        void Climb(params Limb[] order)
        {
            foreach (Limb limb in order) Do(new ClimbMove(limb, holds.Count - 4 + (int)limb));
        }

        void Do(ClimbMove move)
        {
            if (onEasy) moves.Add(move);
            if (onBold) bold.Add(move);
        }
    }
}
