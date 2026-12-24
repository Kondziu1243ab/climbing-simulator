using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace ClimbingSim.Core.Tests
{
    /// <summary>Every board from BoardLayouts, climbed by the steady VirtualPlayer without fatigue. All tests read the same recorded climbs.</summary>
    [Category(Group.Boards)]
    public class BoardTests
    {
        static readonly Tempo[] Tempos = { Tempo.Calm, Tempo.LaterStart, Tempo.SlowHand };
        // The main wall is faster, so the pose is also watched at a quick pace.
        static readonly string[] QuickBoards = { "P1", "P4", "P6k", "P9" };

        static IEnumerable<string> Names => BoardLayouts.All.Select(board => board.Name);

        [OneTimeSetUp]
        public void ClimbEverythingOnce()
        {
            Ascents.Prepare(Names, Tempos);
            Ascents.Prepare(QuickBoards, Tempo.Quick, Tempo.FastRace);
        }

        [TestCaseSource(nameof(Names))]
        public void ModelAscentEndsAsTheBoardPromises(string name)
        {
            foreach (Tempo tempo in new[] { Tempo.Calm, Tempo.LaterStart })
            {
                VirtualPlayerReport report = Ascents.Get(name, tempo).Report;
                Assert.That(report.ReachedTop, Is.EqualTo(!BoardLayouts.Get(name).Impossible), $"{tempo.Name}: {report}");
            }
        }

        [TestCaseSource(nameof(Names))]
        public void BoardCanBeClimbedWithASecondInTheAir(string name)
        {
            VirtualPlayerReport report = Ascents.Get(name, Tempo.SlowHand).Report;
            Assert.That(report.ReachedTop, Is.EqualTo(!BoardLayouts.Get(name).Impossible), report.ToString());
        }

        static IEnumerable<Ascent> AllOf(string name) => (QuickBoards.Contains(name) ? Tempos.Append(Tempo.Quick).Append(Tempo.FastRace) : Tempos).Select(tempo => Ascents.Get(name, tempo));

        /// <summary>Steep boards on which an elbow still comes too close to the wall, until plan 8.2.</summary>
        static readonly string[] ElbowNextToTheWall = { "P5p", "P7", "P7o" };
        /// <summary>On these an elbow goes over the chest for seconds, until plan 8.2.</summary>
        static readonly string[] Overhangs = { "P6k", "P7", "P7o" };

        [TestCaseSource(nameof(Names))]
        public void BodyStaysWhole(string name)
        {
            foreach (Ascent climb in AllOf(name)) Assert.That(climb.Damage, Is.Null, climb.ToString());
        }

        /// <summary>
        /// Puzzle 1: an elbow used to jump by half a metre in one step, whenever two places for it were almost equally good.
        /// A slow throw to the other side is as bad, unless the hand itself moves that far.
        /// </summary>
        [TestCaseSource(nameof(Names))]
        public void ElbowsAndKneesDoNotJump(string name)
        {
            foreach (Ascent climb in AllOf(name))
            {
                Assert.That(climb.JointJump, Is.LessThan(0.051f), climb.ToString());
                Assert.That(climb.ElbowThrows, Is.LessThanOrEqualTo(1), climb.ToString());
                if (!Overhangs.Contains(name)) Assert.That(climb.ElbowAcross, Is.LessThan(1f), climb.ToString());
                if (!ElbowNextToTheWall.Contains(name)) Assert.That(climb.BadJoint, Is.Null, climb.ToString());
            }
        }

        /// <summary>Turned holds make the arms work in unusual directions, and the climber goes sideways.</summary>
        [Test]
        public void TraverseKeepsElbowsOutOfTheTorsoAndEndsUnderTheLastHolds()
        {
            foreach (Ascent climb in AllOf("P4"))
            {
                Assert.That(climb.StartHips.x, Is.EqualTo(-2f).Within(0.1f), "the climber must start between the first holds");
                Assert.That(climb.ElbowToTorso, Is.GreaterThan(0.13f), "elbow inside the torso");
                Assert.That(climb.HandsCrossed, Is.False);
                Assert.That(climb.RestedHips.x, Is.EqualTo(2f).Within(0.4f));
                // The last holds are upside down. The hips have to leave the low position for the better one half a metre higher.
                Assert.That(climb.RestedHips.y, Is.GreaterThan(0.8f));
            }
        }

        [Test]
        public void TableOfAllBoards()
        {
            var table = new StringBuilder("Plansze bez zmęczenia:\n");
            foreach (string name in Names)
                foreach (Tempo tempo in Tempos) table.AppendLine($"{name,-4} {tempo.Name,-20} {Ascents.Get(name, tempo)}");
            TestContext.WriteLine(table);
        }

        /// <summary>Everybody must get the same time for the same climbing. The first climb ran next to others, this one alone.</summary>
        [TestCase("P9"), TestCase("P1")]
        public void SameClimbIsTheSameToTheLastBit(string name) =>
            Assert.That(new Ascent(BoardLayouts.Get(name), Tempo.Calm).Fingerprint, Is.EqualTo(Ascents.Get(name, Tempo.Calm).Fingerprint));

        [Test]
        public void HoldOutOfReachIsReported()
        {
            BoardLayout board = BoardLayouts.Get("P9");
            var handFirst = new BoardLayout("test", "", 0f, board.Holds, new[] { board.Moves[2] });
            VirtualPlayerReport report = VirtualPlayer.Climb(handFirst);
            Assert.That(report.ReachedTop, Is.False);
            Assert.That(report.FirstMiss, Is.EqualTo(0));
        }

        [Test]
        public void MovesUseHoldsMadeForTheirLimb()
        {
            foreach (BoardLayout board in BoardLayouts.All)
            {
                List<HoldData> holds = board.Data();
                for (int i = 0; i < 4; i++)
                    if (board.Start[i] >= 0) Assert.That(holds[board.Start[i]].IsFor((Limb)i), $"{board.Name}, start {i}");
                foreach (ClimbMove move in board.Moves.Where(move => move.Hold >= 0))
                    Assert.That(holds[move.Hold].IsFor(move.Limb), $"{board.Name}, hold {move.Hold}");
            }
        }
    }
}
