using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace ClimbingSim.Core.Tests
{
    /// <summary>
    /// A jump is a shortcut, not a way to win every race (decision of the owner). The price of a jump and the slow return of strength keep it so:
    /// without the price somebody who always jumps would be a third faster than everybody else.
    /// </summary>
    [Category(Group.Wall)]
    public class JumpBalanceTests
    {
        /// <summary>Who reaches the top of the main wall without jumps. The others think too long on its smooth part.</summary>
        static readonly int[] Fast = { 0, 3, 4, 5, 6 };

        static Dictionary<JumpHabit, VirtualPlayerReport[]> Climb(BoardLayout wall, IEnumerable<PlayerStyle> players)
        {
            var habits = new[] { JumpHabit.Never, JumpHabit.Wisely, JumpHabit.Always };
            var climbs = (from habit in habits from player in players select (habit, player)).ToArray();
            VirtualPlayerReport[] reports = climbs.AsParallel().AsOrdered().Select(climb => VirtualPlayer.Climb(wall, climb.player.With(style => style.Jumps = climb.habit))).ToArray();
            for (int i = 0; i < climbs.Length; i++) TestContext.WriteLine($"{climbs[i].habit,-7} {reports[i].RunSeconds,6:F1} s   {reports[i]}");
            return climbs.Select((climb, i) => (climb.habit, report: reports[i])).GroupBy(climb => climb.habit).ToDictionary(group => group.Key, group => group.Select(climb => climb.report).ToArray());
        }

        /// <summary>Average time of those who got to the top, compared with the same people without jumps.</summary>
        static float Time(Dictionary<JumpHabit, VirtualPlayerReport[]> climbs, JumpHabit habit) =>
            climbs[habit].Zip(climbs[JumpHabit.Never], (jumping, climbing) => (jumping, climbing)).Where(pair => pair.jumping.ReachedTop).Average(pair => pair.jumping.RunSeconds / pair.climbing.RunSeconds);

        [Test]
        public void WiseJumpsAreFasterOnTheMainWallAndGreedyOnesFall()
        {
            Dictionary<JumpHabit, VirtualPlayerReport[]> climbs = Climb(SpeedWall.Layout, Fast.Select(i => PlayerStyle.People[i]));
            Assert.That(climbs[JumpHabit.Never].Concat(climbs[JumpHabit.Wisely]).All(report => report.ReachedTop), Is.True, "everybody but the greedy ones");
            Assert.That(climbs[JumpHabit.Never].Sum(report => report.Jumps), Is.Zero);
            Assert.That(Time(climbs, JumpHabit.Wisely), Is.InRange(0.85f, 0.95f));
            Assert.That(climbs[JumpHabit.Always].All(report => report.Fall.HasValue), Is.True, "who always jumps");
        }

        [Test]
        public void OnTheShortWallWiseJumpsAreBetterThanManyJumps()
        {
            Dictionary<JumpHabit, VirtualPlayerReport[]> climbs = Climb(TrialWall.Layout, PlayerStyle.People);
            Assert.That(climbs[JumpHabit.Never].Concat(climbs[JumpHabit.Wisely]).All(report => report.ReachedTop), Is.True, "everybody but the greedy ones");
            float wise = Time(climbs, JumpHabit.Wisely);
            Assert.That(wise, Is.InRange(0.85f, 0.95f));
            Assert.That(Time(climbs, JumpHabit.Always), Is.GreaterThan(wise + 0.02f));
        }
    }
}
