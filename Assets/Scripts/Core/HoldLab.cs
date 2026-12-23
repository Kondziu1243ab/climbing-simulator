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
        /// <summary>The feet stand on it: a foothold, or a hold for hands used as one.</summary>
        public readonly bool OnFeet;

        public HoldUse(HoldSpec spec) : this(spec.Kind.ToString(), spec.Name, spec, spec.Group, 0f, !spec.ForHands) { }

        public HoldUse(string name, string title, HoldSpec spec, HoldGroup group, float turn, bool onFeet)
        {
            Name = name;
            Title = title;
            Spec = spec;
            Group = group;
            Turn = turn;
            OnFeet = onFeet;
        }

        public string Board => "Lab " + Name;
        /// <summary>The ordinary use of a type. The others only turn it around or stand on it.</summary>
        public bool IsType => !IsTurned && !IsStep;
        public bool IsTurned => Turn != 0f;
        /// <summary>A foot on a hold for hands.</summary>
        public bool IsStep => OnFeet && Spec.ForHands;
        /// <summary>Which way the right one pushes in the plane of the wall. Zero for a painted square.</summary>
        public Vector2 Push => Quaternion.Euler(0f, 0f, Turn) * (Vector2)Spec.Data.Direction;

        public override string ToString() => Name;
    }

    /// <summary>
    /// One vertical board for every type of hold, built from HoldCatalog, and for every other use of it: turned so that it needs
    /// another grip, or under a foot.
    /// A new hold gets its board, its place in the scene and its tests without any more code. Only one kind changes between the boards,
    /// so the difference comes from the hold.
    /// </summary>
    public static class HoldLab
    {
        const float FirstHand = 1.5f, FirstFoot = 0.1f, Rise = 0.4f;
        // By name, not the weakest of the catalogue: a new hold must not change the boards of the others.
        const HoldKind EasyHand = HoldKind.Jug, HardHand = HoldKind.SmallEdge, EasyFoot = HoldKind.Foothold, HardFoot = HoldKind.Smear;

        /// <summary>All types as they are in the catalogue, then their other uses. Feet on a deep and on a shallow hold: the rest is in between.</summary>
        public static readonly IReadOnlyList<HoldUse> Uses = HoldCatalog.All.Select(spec => new HoldUse(spec)).Concat(new[]
        {
            Turned("Gaston", "odwrotny boczny", HoldKind.Side),
            Turned("JugUndercling", "podchwyt z klamy", HoldKind.Jug),
            Turned("EdgeUndercling", "podchwyt z krawądki", HoldKind.Edge),
            Step("JugStep", "stopa na klamie", HoldKind.Jug),
            Step("EdgeStep", "stopa na krawądce", HoldKind.Edge)
        }).ToArray();

        public static readonly IReadOnlyList<BoardLayout> Boards = Uses.Select(use => use.IsStep ? BuildLadder(use) : Build(use)).ToArray();

        public static HoldUse Get(HoldKind kind) => Uses.First(use => use.Spec.Kind == kind && use.IsType);

        static HoldUse Turned(string name, string title, HoldKind kind) => new HoldUse(name, title, HoldCatalog.Get(kind), HoldGroup.Directions, 180f, false);

        static HoldUse Step(string name, string title, HoldKind kind) => new HoldUse(name, title, HoldCatalog.Get(kind), HoldGroup.Feet, 0f, true);

        /// <summary>A hold of the left (-1) or of the right (1) limb. The left one is a mirror image, so the pair pushes both ways the same.</summary>
        /// <param name="turn">Degrees for the right one, counter-clockwise, on top of the turn of this use.</param>
        public static HoldPlacement Place(HoldUse use, float side, float y, float turn = 0f)
        {
            Vector3 direction = use.Spec.Data.Direction;
            bool sideways = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
            // A hold that pushes outwards works with wide arms, one that pushes to the middle works close to the body.
            float x = use.OnFeet ? 0.2f : use.Push.x > 0.5f ? 0.45f : 0.25f;
            turn += use.Turn;
            return new HoldPlacement(use.Spec.Kind, side * x, y, side > 0f ? turn : (sideways ? 180f : 0f) - turn);
        }

        /// <summary>
        /// Straight up, turned, next to an easy hold, next to a hard one, and jugs or large footholds at both ends.
        /// A hold with room for two hands also gets two rows where the hands have to share it and take turns. Not a turned one: the room is the same.
        /// </summary>
        static BoardLayout Build(HoldUse tested)
        {
            bool hands = !tested.OnFeet;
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
            if (tested.Spec.Data.TwoHands && tested.IsType)
            {
                Row(tested, tested, shared: true);
                Row(tested, tested, shared: true);
            }
            Row(easy, easy);
            return new BoardLayout(tested.Board, "Laboratorium: " + tested.Title, 0f, holds, moves);
        }

        /// <summary>One ladder for hands and feet. The hands take every hold first and the feet stand on it four rows later, as on most routes in a gym.</summary>
        static BoardLayout BuildLadder(HoldUse tested)
        {
            const int rows = 11, above = 4;
            const float rise = (FirstHand - FirstFoot) / above, x = 0.22f;
            var holds = new List<HoldPlacement>();
            var moves = new List<ClimbMove>();
            for (int row = 0; row < rows; row++)
            {
                holds.Add(new HoldPlacement(tested.Spec.Kind, -x, FirstFoot + row * rise));
                holds.Add(new HoldPlacement(tested.Spec.Kind, x, FirstFoot + row * rise));
            }
            for (int foot = 2; foot + 2 * above < holds.Count; foot += 2)
            {
                moves.Add(new ClimbMove(Limb.RightFoot, foot + 1));
                moves.Add(new ClimbMove(Limb.RightHand, foot + 2 * above + 1));
                moves.Add(new ClimbMove(Limb.LeftFoot, foot));
                moves.Add(new ClimbMove(Limb.LeftHand, foot + 2 * above));
            }
            return new BoardLayout(tested.Board, "Laboratorium: " + tested.Title, 0f, holds, moves, start: new[] { 2 * above, 2 * above + 1, 0, 1 });
        }

        /// <summary>
        /// Half of the way to the next grip: a hold that pushes to the side also gets to push up, the others also push the hand outwards
        /// and the foot inwards.
        /// </summary>
        static float Slant(HoldUse use)
        {
            Vector2 push = use.Push, to = Mathf.Abs(push.x) > Mathf.Abs(push.y) ? Vector2.up : use.OnFeet ? Vector2.left : Vector2.right;
            return 45f * Mathf.Sign(push.x * to.y - push.y * to.x);
        }
    }
}
