using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>What happens after a fall: the rope stops the body, and the climber goes on from the last good holds.</summary>
    [Category(Group.Body)]
    public class ComebackTests
    {
        static readonly ClimberInput LetGo = new ClimberInput { LetGo = true };

        static float Height(ClimberSimulation sim) => Vector3.Dot(sim.Hips, sim.Up);

        /// <summary>Climbs so many moves of a board. A quick and sure player.</summary>
        static ClimberSimulation Climbed(BoardLayout board, int moves, ClimberTuning tuning = null) => Climbed(board, moves, tuning, out _);

        static ClimberSimulation Climbed(BoardLayout board, int moves, ClimberTuning tuning, out VirtualPlayer player)
        {
            ClimberSimulation sim = Create(board, tuning ?? new ClimberTuning()).Wait(1f);
            player = new VirtualPlayer(board.Data(), board.Moves, new PlayerStyle { Pace = 0f, AirTime = 0.3f, Falls = 1 });
            while (!player.Done && player.Index < moves) player.Step(sim, Dt);
            return sim.Wait(0.3f);
        }

        /// <summary>From letting go until the player has the climber back, in steps.</summary>
        static int Fall(ClimberSimulation sim, ClimberInput input = default)
        {
            sim.Step(LetGo, Dt);
            Assert.That(sim.Phase, Is.EqualTo(ClimberPhase.Falling));
            Assert.That(sim.Fall.Value.Reason, Is.EqualTo(FallReason.OnPurpose));
            int steps = 0;
            while (sim.Phase != ClimberPhase.Holding && steps < 1000)
            {
                sim.Step(input, Dt);
                steps++;
            }
            return steps;
        }

        static int[] Holds(ClimberSimulation sim) => Enumerable.Range(0, 4).Select(i => sim.State((Limb)i) == LimbState.Planted ? sim.HoldOf((Limb)i) : -1).ToArray();

        [Test]
        public void EveryFallCostsTheSameTime()
        {
            foreach (int moves in new[] { 0, 3, 14, 40 })
            {
                ClimberSimulation sim = Climbed(SpeedWall.Layout, moves);
                Assert.That(Fall(sim), Is.EqualTo(250), $"after {moves} moves");
                Assert.That(sim.Fall, Is.Null);
                Assert.That(sim.FallCount, Is.EqualTo(1));
            }
        }

        /// <summary>The place depends only on what the climber did before the fall, and three falls in a row lead further and further down.</summary>
        [Test]
        public void ClimberComesBackToHoldsItHadBefore()
        {
            BoardLayout wall = SpeedWall.Layout;
            var had = new List<string>();
            ClimberSimulation sim = Create(wall, new ClimberTuning()).Wait(1f);
            var player = new VirtualPlayer(wall.Data(), wall.Moves, new PlayerStyle { Pace = 0f, AirTime = 0.3f });
            while (player.Index < 60)
            {
                player.Step(sim, Dt);
                if (Holds(sim).All(hold => hold >= 0) && had.LastOrDefault() != string.Join(",", Holds(sim))) had.Add(string.Join(",", Holds(sim)));
            }
            sim.Wait(0.3f);
            int last = had.Count;
            for (int i = 0; i < 3; i++)
            {
                float before = Height(sim);
                Fall(sim);
                int back = had.LastIndexOf(string.Join(",", Holds(sim)));
                Assert.That(back, Is.InRange(0, last - 1), "holds from before the fall, lower than the last time");
                Assert.That(before - Height(sim), Is.InRange(0.95f, 1.7f), $"fall {i + 1}");
                last = back;
            }
        }

        [Test]
        public void NearTheGroundTheClimberStartsAgain()
        {
            ClimberSimulation sim = Climbed(SpeedWall.Layout, 2);
            Fall(sim);
            Assert.That(Holds(sim), Is.EqualTo(SpeedWall.Layout.Start));
        }

        /// <summary>A bad set of holds would only end with the next fall. The left hand here is on a hold that pushes the wrong way.</summary>
        [Test]
        public void ClimberDoesNotComeBackToHoldsThatDidNotCarry()
        {
            BoardLayout wall = SpeedWall.Layout;
            ClimberSimulation tired = Climbed(wall, 24);
            // From here on every step is out of balance: nothing of it may be remembered.
            float good = Height(tired);
            string had = string.Join(",", Holds(tired));
            for (int i = 0; i < 4; i++) tired.SetEnergy((Limb)i, 1f);
            tired.Tuning.residualTolerance = 1e-9f;
            tired.Tuning.canFall = false;
            var player = new VirtualPlayer(wall.Data(), wall.Moves.Skip(24).ToList(), new PlayerStyle { Pace = 0f, AirTime = 0.3f });
            for (int i = 0; i < 6000 && player.Index < 24; i++) player.Step(tired, Dt);
            Assume.That(string.Join(",", Holds(tired)), Is.Not.EqualTo(had));
            float high = Height(tired);
            tired.Tuning.residualTolerance = new ClimberTuning().residualTolerance;
            Fall(tired);
            Assert.That(high - good, Is.GreaterThan(1.5f), "far enough for a comeback above the good holds");
            Assert.That(Height(tired), Is.LessThan(good));
        }

        /// <summary>The highest point of a missed jump is above the holds that it started from. The way back is counted from the holds.</summary>
        [Test]
        public void MissedJumpDoesNotBringTheClimberUp()
        {
            foreach (string name in new[] { "P12", "P12d" })
            {
                BoardLayout gap = BoardLayouts.Get(name);
                ClimberSimulation sim = Create(gap, new ClimberTuning()).Wait(1f);
                float before = Height(sim), highest = 0f;
                // Released at once: too weak to get there.
                var up = new ClimberInput { Jump = true, Move = Vector2.up };
                sim.Hold(up, name == "P12" ? 25 : 80);
                for (int i = 0; i < 400 && sim.FallCount == 0; i++)
                {
                    sim.Step(default, Dt);
                    highest = Mathf.Max(highest, Height(sim));
                }
                Assume.That(sim.Fall?.Reason, Is.EqualTo(FallReason.ShortJump), name);
                Assume.That(highest, Is.GreaterThan(before + 0.1f), name);
                sim.Wait(2.6f);
                Assert.That(sim.Phase, Is.EqualTo(ClimberPhase.Holding));
                Assert.That(Holds(sim), Is.EqualTo(gap.Start), name);
                Assert.That(sim.JumpPhase, Is.EqualTo(JumpPhase.None));
            }
        }

        [Test]
        public void TiredClimberGetsEnoughStrengthToGoOn()
        {
            ClimberSimulation sim = Climbed(SpeedWall.Layout, 24);
            sim.SetEnergy(Limb.LeftHand, 0f);
            sim.SetEnergy(Limb.RightHand, 0.1f);
            sim.SetEnergy(Limb.LeftFoot, 0.8f);
            Fall(sim);
            float least = sim.Tuning.energyAfterFall;
            Assert.That(sim.Energy(Limb.LeftHand), Is.EqualTo(least));
            Assert.That(sim.Energy(Limb.RightHand), Is.EqualTo(least));
            Assert.That(sim.Energy(Limb.LeftFoot), Is.EqualTo(0.8f).Within(0.02f), "a fall gives nothing to a rested limb");
            Assert.That(sim.GraceUsed, Is.Zero);
        }

        /// <summary>
        /// On the steep slopers of the trial wall waiting costs strength. The rope used to bring tired climbers back there, and they fell off again and again.
        /// </summary>
        [Test]
        public void TiredClimberComesBackToRest()
        {
            var results = new List<string>();
            for (int moves = 8; moves <= 32; moves += 4)
            {
                ClimberSimulation sim = Climbed(TrialWall.Layout, moves);
                for (int i = 0; i < 2; i++) sim.SetEnergy((Limb)i, 0.3f);
                Fall(sim);
                float left = sim.Energy(Limb.LeftHand), right = sim.Energy(Limb.RightHand);
                sim.Wait(4f);
                float gained = Mathf.Min(sim.Energy(Limb.LeftHand) - left, sim.Energy(Limb.RightHand) - right);
                results.Add($"after {moves} moves, at {Height(sim):F1} m: {gained:F2}{(gained < 0.05f ? " WRONG" : "")}");
            }
            TestContext.WriteLine(string.Join("\n", results));
            Assert.That(results.Where(result => result.Contains("WRONG")), Is.Empty);
        }

        /// <summary>Letting go must not be the quick way to rest: the climber loses the time of the fall and has to climb the same metre again.</summary>
        [Test]
        public void FallOnPurposeIsNoShortcut()
        {
            BoardLayout wall = SpeedWall.Layout;
            ClimberSimulation resting = Climbed(wall, 24), falling = Climbed(wall, 24, null, out VirtualPlayer player);
            float rest = 0f, back = 0f, high = Height(resting);
            foreach (ClimberSimulation sim in new[] { resting, falling })
                for (int i = 0; i < 4; i++) sim.SetEnergy((Limb)i, 0f);
            while (Mathf.Min(resting.Energy(Limb.LeftHand), resting.Energy(Limb.RightHand)) < resting.Tuning.energyAfterFall && rest < 60f)
            {
                resting.Step(default, Dt);
                rest += Dt;
            }
            falling.Step(LetGo, Dt);
            while (Height(falling) < high - 0.05f || falling.Phase != ClimberPhase.Holding)
            {
                player.Step(falling, Dt);
                back += Dt;
                Assert.That(back, Is.LessThan(60f));
            }
            TestContext.WriteLine($"rest {rest:F1} s, fall and the way back {back:F1} s");
            Assert.That(back, Is.GreaterThan(rest));
        }

        /// <summary>The player has no influence, but a button pressed early works as soon as the climber holds on.</summary>
        [Test]
        public void PlayerWaitsForTheWall()
        {
            var up = new ClimberInput { Selected = Limb.RightHand, Move = Vector2.up };
            ClimberSimulation idle = Climbed(SpeedWall.Layout, 14), busy = Climbed(SpeedWall.Layout, 14);
            Fall(idle);
            Fall(busy, up);
            Assert.That(busy.Hips, Is.EqualTo(idle.Hips));
            Assert.That(busy.ActiveLimb, Is.Null);
            busy.Step(up, Dt);
            Assert.That(busy.ActiveLimb, Is.EqualTo(Limb.RightHand));
        }

        /// <summary>A fall without a scene uses the same rope: free at first, then a soft stop where the simulation wants it.</summary>
        [Test]
        public void RopeStopsTheBodySoftly()
        {
            ClimberSimulation sim = Climbed(SpeedWall.Layout, 40);
            float from = Height(sim), lowest = from;
            sim.Step(LetGo, Dt);
            Assert.That(from - sim.RopeStop, Is.InRange(1f, 2f));
            float speed = Vector3.Dot(sim.Velocity, sim.Up), hardest = 0f;
            for (int i = 0; sim.Phase == ClimberPhase.Falling && i < 199; i++)
            {
                sim.Step(default, Dt);
                float now = Vector3.Dot(sim.Velocity, sim.Up);
                hardest = Mathf.Max(hardest, (now - speed) / Dt / 9.81f + 1f);
                speed = now;
                lowest = Mathf.Min(lowest, Height(sim));
            }
            Assert.That(hardest, Is.InRange(1.5f, 4f), "body weights");
            Assert.That(lowest, Is.GreaterThan(sim.RopeStop - 0.5f));
            Assert.That(Height(sim), Is.EqualTo(sim.RopeStop).Within(0.05f), "hangs still");
        }

        [Test]
        public void WithoutTheRopeTheFallIsTheEnd()
        {
            ClimberSimulation sim = Climbed(SpeedWall.Layout, 14, new ClimberTuning { rope = false });
            sim.Step(LetGo, Dt);
            sim.Wait(5f);
            Assert.That(sim.Phase, Is.EqualTo(ClimberPhase.Falling));
            Assert.That(sim.Fall.HasValue, Is.True);
        }
    }
}
