using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>A type of hold and the way it is screwed to the wall. The same shape turned around is held in another way.</summary>
    public sealed class HoldUse
    {
        /// <summary>Of the type, or its own when the hold is turned.</summary>
        public readonly string Name;
        /// <summary>For the player, in Polish.</summary>
        public readonly string Title;
        public readonly HoldSpec Spec;
        public readonly HoldGroup Group;
        /// <summary>Degrees for the right limb, counter-clockwise. The left one is a mirror image.</summary>
        public readonly float Turn;

        public HoldUse(HoldSpec spec) : this(spec.Kind.ToString(), spec.Name, spec, spec.Group, 0f) { }

        public HoldUse(string name, string title, HoldSpec spec, HoldGroup group, float turn)
        {
            Name = name;
            Title = title;
            Spec = spec;
            Group = group;
            Turn = turn;
        }

        public string Board => "Lab " + Name;
        /// <summary>Not a type of its own, but a type turned around.</summary>
        public bool IsTurned => Turn != 0f;
        /// <summary>Which way the right one pushes in the plane of the wall. Zero for a painted square.</summary>
        public Vector2 Push => Quaternion.Euler(0f, 0f, Turn) * (Vector2)Spec.Data.Direction;

        public override string ToString() => Name;
    }

    /// <summary>
    /// One vertical board for every type of hold, built from HoldCatalog, and for every way to turn it that needs another grip.
    /// A new hold gets its board, its place in the scene and its tests without any more code. Only one kind changes between the boards,
    /// so the difference comes from the hold.
    /// </summary>
    public static class HoldLab
    {
        const float FirstHand = 1.5f, FirstFoot = 0.1f, Rise = 0.4f;
        // By name, not the weakest of the catalogue: a new hold must not change the boards of the others.
        const HoldKind EasyHand = HoldKind.Jug, HardHand = HoldKind.SmallEdge, EasyFoot = HoldKind.Foothold, HardFoot = HoldKind.Smear;

        /// <summary>All types as they are in the catalogue, then the turned ones.</summary>
        public static readonly IReadOnlyList<HoldUse> Uses = HoldCatalog.All.Select(spec => new HoldUse(spec)).Concat(new[]
        {
            Turned("Gaston", "odwrotny boczny", HoldKind.Side),
            Turned("JugUndercling", "podchwyt z klamy", HoldKind.Jug),
            Turned("EdgeUndercling", "podchwyt z krawądki", HoldKind.Edge)
        }).ToArray();

        public static readonly IReadOnlyList<BoardLayout> Boards = Uses.Select(Build).ToArray();

        public static HoldUse Get(HoldKind kind) => Uses.First(use => use.Spec.Kind == kind && !use.IsTurned);

        static HoldUse Turned(string name, string title, HoldKind kind) => new HoldUse(name, title, HoldCatalog.Get(kind), HoldGroup.Directions, 180f);

        /// <summary>A hold of the left (-1) or of the right (1) limb. The left one is a mirror image, so the pair pushes both ways the same.</summary>
        /// <param name="turn">Degrees for the right one, counter-clockwise, on top of the turn of this use.</param>
        public static HoldPlacement Place(HoldUse use, float side, float y, float turn = 0f)
        {
            Vector3 direction = use.Spec.Data.Direction;
            bool sideways = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
            // A hold that pushes outwards works with wide arms, one that pushes to the middle works close to the body.
            float x = !use.Spec.Data.ForHands ? 0.2f : use.Push.x > 0.5f ? 0.45f : 0.25f;
            turn += use.Turn;
            return new HoldPlacement(use.Spec.Kind, side * x, y, side > 0f ? turn : (sideways ? 180f : 0f) - turn);
        }

        /// <summary>
        /// Straight up, turned, next to an easy hold, next to a hard one, and jugs or large footholds at both ends.
        /// A hold with room for two hands also gets two rows where the hands have to share it and take turns. Not a turned one: the room is the same.
        /// </summary>
        static BoardLayout Build(HoldUse tested)
        {
            bool hands = tested.Spec.Data.ForHands;
            HoldUse easy = Get(hands ? EasyHand : EasyFoot), hard = Get(hands ? HardHand : HardFoot);
            var holds = new List<HoldPlacement>();
            var moves = new List<ClimbMove>();
            int row = 0;

            void Row(HoldUse left, HoldUse right, float turn = 0f, bool shared = false)
            {
                float hand = FirstHand + row * Rise, foot = FirstFoot + row * Rise;
                float handTurn = hands ? turn : 0f, footTurn = hands ? 0f : turn;
                int first = holds.Count, rightHand = shared ? first : first + 1;
                if (shared) holds.Add(new HoldPlacement(left.Spec.Kind, 0f, hand, left.Turn));
                else
                {
                    holds.Add(Place(hands ? left : Get(EasyHand), -1f, hand, handTurn));
                    holds.Add(Place(hands ? right : Get(EasyHand), 1f, hand, handTurn));
                }
                holds.Add(Place(hands ? Get(EasyFoot) : left, -1f, foot, footTurn));
                holds.Add(Place(hands ? Get(EasyFoot) : right, 1f, foot, footTurn));
                if (row++ == 0) return;
                moves.Add(new ClimbMove(Limb.RightFoot, rightHand + 2));
                moves.Add(new ClimbMove(Limb.RightHand, rightHand));
                moves.Add(new ClimbMove(Limb.LeftFoot, rightHand + 1));
                moves.Add(new ClimbMove(Limb.LeftHand, first));
            }

            Row(easy, easy);
            Row(tested, tested);
            Row(tested, tested);
            Row(tested, tested, Slant(tested));
            Row(tested, easy);
            Row(hard, tested);
            if (tested.Spec.Data.TwoHands && !tested.IsTurned)
            {
                Row(tested, tested, shared: true);
                Row(tested, tested, shared: true);
            }
            Row(easy, easy);
            return new BoardLayout(tested.Board, "Laboratorium: " + tested.Title, 0f, holds, moves);
        }

        /// <summary>
        /// Half of the way to the next grip: a hold that pushes to the side also gets to push up, the others also push the hand outwards
        /// and the foot inwards.
        /// </summary>
        static float Slant(HoldUse use)
        {
            Vector2 push = use.Push, to = Mathf.Abs(push.x) > Mathf.Abs(push.y) ? Vector2.up : use.Spec.Data.ForHands ? Vector2.right : Vector2.left;
            return 45f * Mathf.Sign(push.x * to.y - push.y * to.x);
        }
    }
}
