using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>One step of a model ascent: a limb takes a hold, or the climber rests.</summary>
    public readonly struct ClimbMove
    {
        public readonly Limb Limb;
        /// <summary>Index of the hold, or -1 for a rest.</summary>
        public readonly int Hold;
        public readonly float RestSeconds;

        public ClimbMove(Limb limb, int hold) : this(limb, hold, 0f) { }
        public static ClimbMove Rest(float seconds) => new ClimbMove(default, -1, seconds);

        ClimbMove(Limb limb, int hold, float restSeconds)
        {
            Limb = limb;
            Hold = hold;
            RestSeconds = restSeconds;
        }
    }

    /// <summary>
    /// A board as data. The scene, the list in the game and the tests are all built from it.
    /// The first four holds are the start: left hand, right hand, left foot, right foot.
    /// </summary>
    public sealed class BoardLayout
    {
        public string Name { get; }
        /// <summary>Shown to the player, in Polish.</summary>
        public string Title { get; }
        /// <summary>Degrees past vertical.</summary>
        public float Overhang { get; }
        /// <summary>The model ascent must fail here. This is what the board shows.</summary>
        public bool Impossible { get; }
        public IReadOnlyList<HoldPlacement> Holds { get; }
        public IReadOnlyList<ClimbMove> Moves { get; }

        public Vector3 Up => Quaternion.Euler(-Overhang, 0f, 0f) * Vector3.up;

        public BoardLayout(string name, string title, float overhang, IReadOnlyList<HoldPlacement> holds,
            IReadOnlyList<ClimbMove> moves, bool impossible = false)
        {
            Name = name;
            Title = title;
            Overhang = overhang;
            Holds = holds;
            Moves = moves;
            Impossible = impossible;
        }

        public List<HoldData> Data() => Holds.Select(hold => hold.ToData()).ToList();
    }

    /// <summary>Test boards from docs/analiza/04-plansze-testowe-i-szkielet.md, the same as in test_boards.py.</summary>
    public static class BoardLayouts
    {
        public static readonly int[] Start = { 0, 1, 2, 3 };
        static readonly Limb[] LadderOrder = { Limb.RightFoot, Limb.RightHand, Limb.LeftFoot, Limb.LeftHand };
        const float FirstHand = 1.5f, FirstFoot = 0.1f, Spacing = 0.35f;

        /// <summary>A new entry here is a new board in the scene, in the game and in the table of tests.</summary>
        public static readonly IReadOnlyList<BoardLayout> All = new[]
        {
            Ladder("P1", "drabinka z klam, pion", 0f, HoldKind.Jug),
            Ladder("P2", "krawądki 20 mm, pion", 0f, HoldKind.Edge),
            Ladder("P2m", "małe krawądki, pion", 0f, HoldKind.SmallEdge),
            Ladder("P3", "klamy, stopy na gładkiej ścianie", 0f, HoldKind.Jug, HoldKind.Smear),
            Ladder("P5", "oblaki, pion", 0f, HoldKind.Sloper),
            Ladder("P5p", "oblaki, przewieszenie 15° (nie do przejścia)", 15f, HoldKind.Sloper, impossible: true),
            Ladder("P6", "klamy, przewieszenie 45°", 45f, HoldKind.Jug),
            Ladder("P6k", "krawądki 20 mm, przewieszenie 30°", 30f, HoldKind.Edge),
            Ladder("P7", "małe krawądki, przewieszenie 16°", 16f, HoldKind.SmallEdge, rows: 7),
            Ladder("P7o", "jak P7, z odpoczynkiem na klamach", 16f, HoldKind.SmallEdge, rows: 7, restRow: 3),
            FarHold()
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
