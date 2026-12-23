using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// One vertical board for every type of hold, built from HoldCatalog. A new hold gets its board, its place in the scene and its tests
    /// without any more code. Only one kind changes between the boards, so the difference comes from the hold.
    /// </summary>
    public static class HoldLab
    {
        const float FirstHand = 1.5f, FirstFoot = 0.1f, Rise = 0.4f;
        // By name, not the weakest of the catalogue: a new hold must not change the boards of the others.
        const HoldKind EasyHand = HoldKind.Jug, HardHand = HoldKind.SmallEdge, EasyFoot = HoldKind.Foothold, HardFoot = HoldKind.Smear;

        public static readonly IReadOnlyList<BoardLayout> Boards = HoldCatalog.All.Select(Build).ToArray();

        public static string NameOf(HoldKind kind) => "Lab " + kind;

        /// <summary>A hold of the left (-1) or of the right (1) limb. The left one is a mirror image, so the pair pushes both ways the same.</summary>
        /// <param name="turn">Degrees for the right one, counter-clockwise.</param>
        public static HoldPlacement Place(HoldKind kind, float side, float y, float turn = 0f)
        {
            Vector3 direction = HoldCatalog.Get(kind).Data.Direction;
            bool sideways = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
            // A hold that pushes sideways works with wide arms.
            float x = !HoldCatalog.Get(kind).Data.ForHands ? 0.2f : sideways ? 0.45f : 0.25f;
            return new HoldPlacement(kind, side * x, y, side > 0f ? turn : (sideways ? 180f : 0f) - turn);
        }

        /// <summary>
        /// Straight up, turned, next to an easy hold, next to a hard one, and jugs or large footholds at both ends.
        /// A hold with room for two hands also gets two rows where the hands have to share it and take turns.
        /// </summary>
        static BoardLayout Build(HoldSpec spec)
        {
            bool hands = spec.Data.ForHands;
            HoldKind tested = spec.Kind, easy = hands ? EasyHand : EasyFoot, hard = hands ? HardHand : HardFoot;
            var holds = new List<HoldPlacement>();
            var moves = new List<ClimbMove>();
            int row = 0;

            void Row(HoldKind left, HoldKind right, float turn = 0f, bool shared = false)
            {
                float hand = FirstHand + row * Rise, foot = FirstFoot + row * Rise;
                float handTurn = hands ? turn : 0f, footTurn = hands ? 0f : turn;
                int first = holds.Count, rightHand = shared ? first : first + 1;
                if (shared) holds.Add(new HoldPlacement(left, 0f, hand));
                else
                {
                    holds.Add(Place(hands ? left : EasyHand, -1f, hand, handTurn));
                    holds.Add(Place(hands ? right : EasyHand, 1f, hand, handTurn));
                }
                holds.Add(Place(hands ? EasyFoot : left, -1f, foot, footTurn));
                holds.Add(Place(hands ? EasyFoot : right, 1f, foot, footTurn));
                if (row++ == 0) return;
                moves.Add(new ClimbMove(Limb.RightFoot, rightHand + 2));
                moves.Add(new ClimbMove(Limb.RightHand, rightHand));
                moves.Add(new ClimbMove(Limb.LeftFoot, rightHand + 1));
                moves.Add(new ClimbMove(Limb.LeftHand, first));
            }

            Row(easy, easy);
            Row(tested, tested);
            Row(tested, tested);
            Row(tested, tested, Slant(spec));
            Row(tested, easy);
            Row(hard, tested);
            if (spec.Data.TwoHands)
            {
                Row(tested, tested, shared: true);
                Row(tested, tested, shared: true);
            }
            Row(easy, easy);
            return new BoardLayout(NameOf(tested), "Laboratorium: " + spec.Name, 0f, holds, moves);
        }

        /// <summary>The turn after which the hold pushes up and to the side at 45 degrees: a hand is pulled outwards, a foot is held from outside.</summary>
        static float Slant(HoldSpec spec)
        {
            Vector3 direction = spec.Data.Direction;
            bool sideways = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
            return spec.Data.ForHands && !sideways ? -45f : 45f;
        }
    }
}
