using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>One step of a model ascent: a limb takes a hold, both hands jump, a hand touches a point, or the climber rests.</summary>
    public readonly struct ClimbMove
    {
        public readonly Limb Limb;
        /// <summary>Index of the hold, or -1 when nothing is taken. In a jump the one of the left hand.</summary>
        public readonly int Hold;
        /// <summary>In a jump the hold of the right hand, otherwise -1.</summary>
        public readonly int Right;
        /// <summary>Point to touch, or null.</summary>
        public readonly Vector2? Touched;
        public readonly float RestSeconds;

        public bool IsJump => Right >= 0;

        public ClimbMove(Limb limb, int hold) : this(limb, hold, null, 0f) { }
        /// <summary>From both hands and the feet to two higher holds, or to one for both hands.</summary>
        public static ClimbMove Jump(int left, int right) => new ClimbMove(Limb.LeftHand, left, null, 0f, right);
        public static ClimbMove Rest(float seconds) => new ClimbMove(default, -1, null, seconds);
        public static ClimbMove Touch(Limb hand, Vector2 point) => new ClimbMove(hand, -1, point, 0f);

        ClimbMove(Limb limb, int hold, Vector2? touched, float restSeconds, int right = -1)
        {
            Limb = limb;
            Hold = hold;
            Right = right;
            Touched = touched;
            RestSeconds = restSeconds;
        }
    }

    /// <summary>
    /// A board as data. The scene, the list in the game and the tests are all built from it.
    /// Unless the board says otherwise, the first four holds are the start.
    /// </summary>
    public sealed class BoardLayout
    {
        public string Name { get; }
        /// <summary>Shown to the player, in Polish.</summary>
        public string Title { get; }
        /// <summary>Degrees past vertical.</summary>
        public float Overhang { get; }
        /// <summary>Width of the wall in metres.</summary>
        public float Width { get; }
        /// <summary>The model ascent must fail here. This is what the board shows.</summary>
        public bool Impossible { get; }
        public IReadOnlyList<HoldPlacement> Holds { get; }
        /// <summary>Holds of the left hand, right hand, left foot and right foot. -1 for a limb that starts without a hold.</summary>
        public int[] Start { get; }
        public IReadOnlyList<ClimbMove> Moves { get; }
        /// <summary>The same wall by its bolder ways: shorter and riskier. Null when there is only one way.</summary>
        public BoardLayout Bold { get; }
        /// <summary>Only on walls climbed against the clock.</summary>
        public FinishButton? Finish { get; }

        public Vector3 Up => Quaternion.Euler(-Overhang, 0f, 0f) * Vector3.up;

        public BoardLayout(string name, string title, float overhang, IReadOnlyList<HoldPlacement> holds,
            IReadOnlyList<ClimbMove> moves, bool impossible = false, float width = 2.4f, int[] start = null, FinishButton? finish = null,
            IReadOnlyList<ClimbMove> boldMoves = null)
        {
            Finish = finish;
            Start = start ?? new[] { 0, 1, 2, 3 };
            Name = name;
            Title = title;
            Overhang = overhang;
            Holds = holds;
            Moves = moves;
            Impossible = impossible;
            Width = width;
            if (boldMoves != null) Bold = new BoardLayout(name, title, overhang, holds, boldMoves, impossible, width, start, finish);
        }

        public List<HoldData> Data() => Holds.Select(hold => hold.ToData()).ToList();
    }

    /// <summary>Test boards from docs/analiza/04-plansze-testowe-i-szkielet.md, the same as in test_boards.py.</summary>
    public static class BoardLayouts
    {
        static readonly Limb[] LadderOrder = { Limb.RightFoot, Limb.RightHand, Limb.LeftFoot, Limb.LeftHand };
        const float FirstHand = 1.5f, FirstFoot = 0.1f, Spacing = 0.35f;

        /// <summary>A new entry here is a new board in the scene, in the game and in the table of tests.</summary>
        public static readonly IReadOnlyList<BoardLayout> All = new[]
        {
            Ladder("P1", "drabinka z klam, pion", 0f, HoldKind.Jug),
            // Next to P1 on purpose: only the footholds differ.
            Ladder("P3", "jak P1, ale stopy na gładkiej ścianie", 0f, HoldKind.Jug, HoldKind.Smear),
            Ladder("P2", "krawądki 20 mm, pion", 0f, HoldKind.Edge),
            Ladder("P2m", "małe krawądki, pion", 0f, HoldKind.SmallEdge),
            Clock(),
            Ladder("P5", "oblaki, pion", 0f, HoldKind.Sloper),
            Ladder("P5p", "oblaki, przewieszenie 15° (nie do przejścia)", 15f, HoldKind.Sloper, impossible: true),
            Ladder("P6", "klamy, przewieszenie 45°", 45f, HoldKind.Jug),
            Ladder("P6k", "krawądki 20 mm, przewieszenie 30°", 30f, HoldKind.Edge),
            Ladder("P7", "małe krawądki, przewieszenie 25,5°", 25.5f, HoldKind.SmallEdge, rows: 7),
            Ladder("P7o", "jak P7, z odpoczynkiem na klamach", 25.5f, HoldKind.SmallEdge, rows: 7, restRow: 3),
            FarHold(),
            BarnDoor(),
            Gap("P12", "przerwa 0,9 m, tylko skokiem", 0.9f),
            Gap("P12d", "przerwa 1,3 m (nie do przejścia)", 1.3f, impossible: true),
            Gap("P13", "skok w bok i w górę", 0.5f, 0.6f)
        };

        public static BoardLayout Get(string name) => All.First(board => board.Name == name);

        /// <summary>Rows of two hands and two feet, climbed limb by limb. The rest row has jugs and a break of ten seconds.</summary>
        static BoardLayout Ladder(string name, string title, float overhang, HoldKind hand, HoldKind foot = HoldKind.Foothold,
            int rows = 5, int restRow = -1, bool impossible = false)
        {
            var holds = new List<HoldPlacement>();
            var moves = new List<ClimbMove>();
            for (int row = 0; row <= rows; row++)
            {
                HoldKind kind = row == restRow ? HoldKind.Jug : hand;
                float y = row * Spacing;
                holds.Add(new HoldPlacement(kind, -0.25f, FirstHand + y));
                holds.Add(new HoldPlacement(kind, 0.25f, FirstHand + y));
                holds.Add(new HoldPlacement(foot, -0.2f, FirstFoot + y));
                holds.Add(new HoldPlacement(foot, 0.2f, FirstFoot + y));
                if (row == 0) continue;
                foreach (Limb limb in LadderOrder) moves.Add(new ClimbMove(limb, 4 * row + (int)limb));
                if (row == restRow) moves.Add(ClimbMove.Rest(10f));
            }
            return new BoardLayout(name, $"{name}: {title}", overhang, holds, moves, impossible);
        }

        /// <summary>
        /// P4: five pairs of the same edge, each pair turned by another 45 degrees, left and right mirrored.
        /// Between them hang pairs of jugs, so the climber tries every edge from a safe place.
        /// </summary>
        static BoardLayout Clock()
        {
            const int stations = 5, firstJug = 4 * stations;
            const float distance = 1f;
            var holds = new List<HoldPlacement>();
            for (int k = 0; k < stations; k++)
            {
                float x = (k - (stations - 1) / 2f) * distance;
                holds.Add(new HoldPlacement(HoldKind.Edge, x - 0.25f, FirstHand, -45f * k));
                holds.Add(new HoldPlacement(HoldKind.Edge, x + 0.25f, FirstHand, 45f * k));
                holds.Add(new HoldPlacement(HoldKind.Foothold, x - 0.25f, FirstFoot));
                holds.Add(new HoldPlacement(HoldKind.Foothold, x + 0.25f, FirstFoot));
            }
            for (int k = 0; k < stations - 1; k++)
            {
                float x = (k + 0.5f - (stations - 1) / 2f) * distance;
                holds.Add(new HoldPlacement(HoldKind.Jug, x - 0.15f, FirstHand - 0.2f));
                holds.Add(new HoldPlacement(HoldKind.Jug, x + 0.15f, FirstHand - 0.2f));
            }
            // The order matters: with one hand on a turned edge the feet have to stand right.
            var moves = new List<ClimbMove>();
            for (int k = 0; k < stations - 1; k++)
            {
                int here = 4 * k, next = here + 4, jug = firstJug + 2 * k;
                moves.Add(new ClimbMove(Limb.RightFoot, next + (int)Limb.LeftFoot));
                moves.Add(new ClimbMove(Limb.RightHand, jug + 1));
                moves.Add(new ClimbMove(Limb.LeftHand, jug));
                moves.Add(new ClimbMove(Limb.LeftFoot, here + (int)Limb.RightFoot));
                moves.Add(new ClimbMove(Limb.RightFoot, next + (int)Limb.RightFoot));
                moves.Add(new ClimbMove(Limb.RightHand, next + (int)Limb.RightHand));
                moves.Add(new ClimbMove(Limb.LeftFoot, next + (int)Limb.LeftFoot));
                moves.Add(new ClimbMove(Limb.LeftHand, next + (int)Limb.LeftHand));
            }
            return new BoardLayout("P4", "P4: zegar, ta sama krawądka obracana co 45°", 8f, holds, moves, width: 5.2f);
        }

        /// <summary>P10: only the left side holds on, so the right side swings away from the wall like a door.</summary>
        static BoardLayout BarnDoor()
        {
            var holds = new[]
            {
                new HoldPlacement(HoldKind.Jug, -0.25f, FirstHand), new HoldPlacement(HoldKind.Foothold, -0.2f, FirstFoot),
                new HoldPlacement(HoldKind.Jug, 0.45f, FirstHand + 0.1f)
            };
            return new BoardLayout("P10", "P10: drzwi od stodoły (trzyma tylko lewa strona)", 30f, holds,
                new[] { new ClimbMove(Limb.RightHand, 2) }, start: new[] { 0, -1, 1, -1 });
        }

        /// <summary>
        /// P12 and P13: a gap to jump over, and above it one more row to climb on. On P12 there is no way without a jump,
        /// because the feet of the upper row are higher than usual: 20 cm lower somebody could step on them and reach the jugs.
        /// </summary>
        static BoardLayout Gap(string name, string title, float rise, float shift = 0f, bool impossible = false)
        {
            var holds = new List<HoldPlacement>();
            const float highFeet = 0.2f;
            void Row(float x, float hands, float feet)
            {
                holds.Add(new HoldPlacement(HoldKind.Jug, x - 0.25f, hands));
                holds.Add(new HoldPlacement(HoldKind.Jug, x + 0.25f, hands));
                holds.Add(new HoldPlacement(HoldKind.Foothold, x - 0.2f, feet));
                holds.Add(new HoldPlacement(HoldKind.Foothold, x + 0.2f, feet));
            }
            Row(0f, FirstHand, FirstFoot);
            Row(shift, FirstHand + rise, FirstFoot + rise + highFeet);
            Row(shift, FirstHand + rise + Spacing, FirstFoot + rise + highFeet + Spacing);
            var moves = new List<ClimbMove> { ClimbMove.Jump(4, 5), new ClimbMove(Limb.LeftFoot, 6), new ClimbMove(Limb.RightFoot, 7) };
            foreach (Limb limb in LadderOrder) moves.Add(new ClimbMove(limb, 8 + (int)limb));
            return new BoardLayout(name, $"{name}: {title}", 0f, holds, moves, impossible, width: 3f);
        }

        /// <summary>P9: the far jug (index 6) is reachable only after both feet move up (indices 4 and 5).</summary>
        static BoardLayout FarHold()
        {
            var holds = new[]
            {
                new HoldPlacement(HoldKind.Jug, -0.25f, FirstHand), new HoldPlacement(HoldKind.Jug, 0.25f, FirstHand),
                new HoldPlacement(HoldKind.Foothold, -0.2f, FirstFoot), new HoldPlacement(HoldKind.Foothold, 0.2f, FirstFoot),
                new HoldPlacement(HoldKind.Foothold, -0.2f, 0.55f), new HoldPlacement(HoldKind.Foothold, 0.2f, 0.55f),
                new HoldPlacement(HoldKind.Jug, 0.25f, 2.15f)
            };
            var moves = new[]
            {
                new ClimbMove(Limb.RightFoot, 5), new ClimbMove(Limb.LeftFoot, 4), new ClimbMove(Limb.RightHand, 6)
            };
            return new BoardLayout("P9", "P9: daleki chwyt (najpierw podnieś stopy)", 0f, holds, moves);
        }
    }
}
