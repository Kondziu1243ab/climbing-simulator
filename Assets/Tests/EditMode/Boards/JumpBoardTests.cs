using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace ClimbingSim.Core.Tests
{
    /// <summary>P12, P12d and P13: places that ask for a jump. Everything as in the game, climbed by the eight people with a pad.</summary>
    [Category(Group.Boards)]
    public class JumpBoardTests
    {
        static VirtualPlayerReport[] Climb(BoardLayout board, IEnumerable<PlayerStyle> players) =>
            players.AsParallel().AsOrdered().Select(player => VirtualPlayer.Climb(board, player)).ToArray();

        [TestCase("P12"), TestCase("P13")]
        public void EverybodyGetsOverTheGapWithOneJump(string name)
        {
            foreach (VirtualPlayerReport report in Climb(BoardLayouts.Get(name), PlayerStyle.People))
            {
                Assert.That(report.ReachedTop, Is.True, report.ToString());
                Assert.That(report.Jumps, Is.EqualTo(1), report.ToString());
            }
        }

        /// <summary>Otherwise the board would not show what it is for. All 24 orders of the four limbs, each move with three attempts.</summary>
        [Test]
        public void NobodyGetsOverTheGapWithoutAJump()
        {
            BoardLayout board = BoardLayouts.Get("P12");
            var limbs = new[] { Limb.LeftHand, Limb.RightHand, Limb.LeftFoot, Limb.RightFoot };
            IEnumerable<BoardLayout> orders = from a in limbs from b in limbs from c in limbs from d in limbs where new[] { a, b, c, d }.Distinct().Count() == 4
                select new BoardLayout("test", "", 0f, board.Holds, new[] { a, b, c, d }.Select(limb => new ClimbMove(limb, 4 + (int)limb)).ToList());
            VirtualPlayerReport[] reports = orders.AsParallel()
                .Select(order => VirtualPlayer.Climb(order, new PlayerStyle { Attempts = 3, Limit = 1.5f }, new ClimberTuning { fatigue = false })).ToArray();
            Assert.That(reports.Length, Is.EqualTo(24));
            Assert.That(reports.Where(report => report.ReachedTop), Is.Empty);
        }

        [Test]
        public void TooWideGapEndsWithAShortJump()
        {
            foreach (VirtualPlayerReport report in Climb(BoardLayouts.Get("P12d"), PlayerStyle.People))
                Assert.That(report.Fall?.Reason, Is.EqualTo(FallReason.ShortJump), report.ToString());
        }

        [Test]
        public void ShortcutsAreOnlyForThoseWhoJump()
        {
            BoardLayout ladder = BoardLayouts.Get("P1");
            PlayerStyle person = PlayerStyle.People[0];
            VirtualPlayerReport never = VirtualPlayer.Climb(ladder, person), wise = VirtualPlayer.Climb(ladder, person.With(style => style.Jumps = JumpHabit.Wisely));
            TestContext.WriteLine($"{never}\n{wise}");
            Assert.That(never.Jumps, Is.Zero);
            Assert.That(wise.Jumps, Is.GreaterThan(0));
            Assert.That(wise.ReachedTop, Is.True, "both hands, the feet and nothing between them");
            Assert.That(wise.Moves, Is.LessThan(never.Moves));
        }

        /// <summary>The colour of the holds is the only thing that a person can see before a jump.</summary>
        [Test]
        public void WhoSeesNoGreenClimbsOn()
        {
            // Muscles this slow still lift the body off its holds, but not as far as the next row but one.
            VirtualPlayerReport report = VirtualPlayer.Climb(BoardLayouts.Get("P1"), PlayerStyle.People[0].With(style => style.Jumps = JumpHabit.Wisely), new ClimberTuning { jumpSpeed = 2f });
            Assert.That(report.Jumps, Is.Zero, report.ToString());
            Assert.That(report.ReachedTop, Is.True, report.ToString());
            Assert.That(report.Moves, Is.EqualTo(BoardLayouts.Get("P1").Moves.Count), "every move again");
        }
    }
}
