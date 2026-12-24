using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The player that climbs in tests, measurements and films: mistakes, order of moves, and always the same climb (plan 4.6).</summary>
    [Category(Group.Boards)]
    public class VirtualPlayerTests
    {
        static readonly PlayerStyle Person = PlayerStyle.People[0];

        /// <summary>
        /// Laid like a real wall, not like P1: there a foothold is 5 cm from an old jug, and a hand with a dead zone stops between them.
        /// </summary>
        static readonly BoardLayout Ladder = Wall(route =>
        {
            for (int i = 0; i < 5; i++) route.Row(HoldKind.Jug, 0.45f);
        });

        /// <summary>A little of everything that the main wall has.</summary>
        static readonly BoardLayout Mixture = Wall(route =>
        {
            route.Row(HoldKind.Edge, 0.4f, 0.2f);
            route.Row(HoldKind.Edge, 0.4f, -0.2f);
            route.Row(HoldKind.Side, 0.4f, halfWidth: 0.5f, turn: 180f);
            route.Row(HoldKind.Jug, 0.4f);
            for (int i = 0; i < 2; i++) route.Row(HoldKind.Jug, 0.35f, foot: HoldKind.Smear);
            for (int i = 0; i < 2; i++) route.FarRow(HoldKind.Jug, 0.6f);
            for (int i = 0; i < 2; i++) route.Row(HoldKind.SmallEdge, 0.4f, halfWidth: 0.2f);
            route.Row(HoldKind.Edge, 0.45f, halfWidth: 0.4f, turn: 35f);
        });

        static BoardLayout Wall(System.Action<Route> rows)
        {
            var route = new Route();
            rows(route);
            return route.Finish("test", "", new Vector2(0f, route.Hands + 0.5f));
        }

        /// <summary>Every fourth move goes wrong, in all three ways.</summary>
        static PlayerStyle Clumsy(int seed) => Person.With(style =>
        {
            style.Seed = seed;
            style.Order = MoveOrder.Mixed;
            style.WrongHold = style.EarlyRelease = style.Hesitation = 0.08f;
        });

        [Test]
        public void SameNumberGivesTheSameClimbAndAnotherOneDoesNot()
        {
            var climbs = new Watched[4];
            Parallel.For(0, 4, i => climbs[i] = new Watched(Ladder, Clumsy(i < 2 ? 5 : 4 + i)));
            Assert.That(climbs[1].Fingerprint, Is.EqualTo(climbs[0].Fingerprint));
            Assert.That(climbs.Select(climb => climb.Fingerprint).Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void NumberWithoutMistakesChangesNothing() =>
            Assert.That(new Watched(Ladder, Person.With(style => style.Seed = 7)).Fingerprint, Is.EqualTo(new Watched(Ladder, Person).Fingerprint));

        /// <summary>The pace is not a mistake: a slower player has to go wrong in the same moves.</summary>
        [Test]
        public void MistakesDoNotDependOnThePace()
        {
            PlayerStyle fast = Person.With(style => { style.Seed = 3; style.WrongHold = 0.4f; });
            int[] quick = new Watched(Ladder, fast).WrongGrabs, slow = new Watched(Ladder, fast.With(style => style.Rest = 0.4f)).WrongGrabs;
            Assert.That(quick.Length, Is.GreaterThan(2));
            Assert.That(slow, Is.EqualTo(quick));
        }

        [Test]
        public void WrongHoldIsTakenFirstAndThenLeft()
        {
            var climb = new Watched(Ladder, Person.With(style => style.WrongHold = 1f));
            Assert.That(climb.Report.ReachedTop, Is.True, climb.Report.ToString());
            Assert.That(climb.WrongGrabs.Length, Is.GreaterThan(climb.Report.Moves / 2), "most wrong holds are in reach");
            Assert.That(climb.Report.Missed, Is.Empty, "a mistake is not a miss");
        }

        [Test]
        public void EarlyReleaseBringsTheLimbBackToItsHold()
        {
            var climb = new Watched(Ladder, Person.With(style => style.EarlyRelease = 1f));
            Assert.That(climb.Report.ReachedTop, Is.True, climb.Report.ToString());
            Assert.That(climb.Returns, Is.GreaterThan(climb.Report.Moves / 2));
            // Now and then another hold is close enough to be taken on the way.
            Assert.That(climb.Returns + climb.Grabs.Count, Is.EqualTo(climb.Report.Moves - 1 + climb.Report.Mistakes), "one more grab for every mistake");
        }

        [Test]
        public void HesitationKeepsTheLimbInTheAir()
        {
            var sure = new Watched(Ladder, Person);
            var unsure = new Watched(Ladder, Person.With(style => style.Hesitation = 1f));
            Assert.That(unsure.Report.ReachedTop, Is.True, unsure.Report.ToString());
            Assert.That(unsure.Report.Mistakes, Is.EqualTo(unsure.Report.Moves - 1), "all but the touch");
            Assert.That((unsure.Report.RunSeconds - sure.Report.RunSeconds) / unsure.Report.Mistakes, Is.InRange(0.7f, 1.3f), "about a second per move");
            Assert.That(unsure.Grabs, Is.EqualTo(sure.Grabs), "the holds are the same");
        }

        [TestCase(MoveOrder.FeetFirst), TestCase(MoveOrder.HandsFirst), TestCase(MoveOrder.Mixed)]
        public void EveryOrderClimbsTheLadder(MoveOrder order)
        {
            var climb = new Watched(Ladder, Person.With(style => { style.Order = order; style.Seed = 2; }));
            Assert.That(climb.Report.ReachedTop, Is.True, climb.Report.ToString());
            Limb[][] rows = climb.Grabs.Select((grab, i) => (grab.Limb, Row: i / 4)).GroupBy(grab => grab.Row, grab => grab.Limb).Select(row => row.ToArray()).ToArray();
            foreach (Limb[] row in rows)
            {
                Assert.That(row, Is.Unique, "every limb once in a row");
                if (order != MoveOrder.Mixed) Assert.That(row.Take(2).All(limb => limb.IsHand()), Is.EqualTo(order == MoveOrder.HandsFirst));
            }
            if (order == MoveOrder.Mixed) Assert.That(rows.Select(row => string.Join(" ", row)).Distinct().Count(), Is.GreaterThan(2));
        }

        /// <summary>P9: the jug is too far for a climber on low feet. A person then moves the feet and tries again.</summary>
        [Test]
        public void HandThatDoesNotReachWaitsForTheFeet()
        {
            var climb = new Watched(BoardLayouts.Get("P9"), Person.With(style => style.Order = MoveOrder.HandsFirst));
            Assert.That(climb.Report.ReachedTop, Is.True, climb.Report.ToString());
            Assert.That(climb.Report.Missed, Is.EqualTo(new[] { 2 }));
            Assert.That(climb.Grabs.Last().Hold, Is.EqualTo(6));
        }

        /// <summary>In Play Mode the input goes through the pad and reaches the climber a frame or two later (found in the first film).</summary>
        [Test]
        public void InputThatComesLateIsNotAMiss()
        {
            List<HoldData> holds = Ladder.Data();
            ClimberSimulation sim = Create(Ladder).Wait(1f);
            var player = new VirtualPlayer(holds, Ladder.Moves.Where(move => move.Hold >= 0).ToList(), Person);
            var onTheWay = new Queue<ClimberInput>(new ClimberInput[7]);
            for (int step = 0; step < 6000 && !player.Done; step++)
            {
                onTheWay.Enqueue(player.Input(sim));
                sim.Step(onTheWay.Dequeue(), Dt);
                player.Look(sim, Dt);
            }
            Assert.That(player.Report.Done, Is.EqualTo(player.Report.Moves));
            Assert.That(player.Report.Missed, Is.Empty);
        }

        [Test]
        public void PlayerWithoutAWayOutStops()
        {
            BoardLayout board = BoardLayouts.Get("P9");
            // The far jug without help of the feet, and then a move that would be easy.
            var handOnly = new BoardLayout("test", "", 0f, board.Holds, new[] { board.Moves[2], new ClimbMove(Limb.RightHand, 1) });
            VirtualPlayerReport stubborn = VirtualPlayer.Climb(handOnly, Person), steady = VirtualPlayer.Climb(handOnly);
            Assert.That(stubborn.FirstMiss, Is.EqualTo(0));
            Assert.That(stubborn.Missed.Count, Is.EqualTo(Person.Attempts));
            Assert.That(stubborn.Done, Is.EqualTo(0), "stops at the hold out of reach");
            Assert.That(steady.Done, Is.EqualTo(1), "the one that measures boards goes on");
        }

        /// <summary>
        /// Mistakes bring the body to places that no plan has. Elbows and wrists are not checked: a hand that leaves a hold right next to
        /// its shoulder still pushes them too far for up to 0.1 s, with and without mistakes (plan 3.11).
        /// </summary>
        [Test]
        public void ClumsyPlayersReachTheButtonInOnePiece()
        {
            var climbs = new Watched[4];
            Parallel.For(0, 4, i => climbs[i] = new Watched(Mixture, Clumsy(i + 1)));
            foreach (Watched climb in climbs)
            {
                TestContext.WriteLine($"{climb.Report}   błędy {climb.Report.Mistakes}, pudła {climb.Report.Missed.Count}");
                Assert.That(climb.Broken, Is.Null);
                // Somebody may run out of grace, and in the game that is a fall. The way up has to stay open.
                Assert.That(climb.Report.Done, Is.EqualTo(climb.Report.Moves), climb.Report.ToString());
            }
            Assert.That(climbs.Sum(climb => climb.Report.Mistakes), Is.GreaterThan(8));
        }

        /// <summary>A climb with everything that these tests ask about.</summary>
        sealed class Watched
        {
            public readonly VirtualPlayerReport Report;
            public readonly List<(Limb Limb, int Hold)> Grabs = new List<(Limb, int)>();
            /// <summary>Numbers of the grabs of holds that are not in the plan of the limb at that time.</summary>
            public readonly int[] WrongGrabs;
            /// <summary>How many times a limb came back to the hold it had left.</summary>
            public readonly int Returns;
            public readonly string Broken;
            public readonly ulong Fingerprint = 14695981039346656037UL;

            public Watched(BoardLayout board, PlayerStyle style)
            {
                List<HoldData> holds = board.Data();
                int grabs = 0, returns = 0;
                string broken = null;
                ulong print = Fingerprint;
                int[] last = board.Start.ToArray();
                // This is about the player, not about the wall: whoever runs out of balance climbs on (falls: FallTests).
                Report = VirtualPlayer.Climb(board, style, new ClimberTuning { canFall = false }, watch: sim =>
                {
                    broken ??= sim.Damage(holds);
                    foreach (float value in new[] { sim.Hips.x, sim.Hips.y, sim.Hips.z, sim.Pose.Middle[0].x, sim.Residual })
                        print = unchecked((print ^ (uint)System.BitConverter.SingleToInt32Bits(value)) * 1099511628211UL);
                    if (sim.GrabCount == grabs) return;
                    grabs = sim.GrabCount;
                    Limb limb = sim.LastGrabbed;
                    int hold = sim.HoldOf(limb);
                    if (last[(int)limb] == hold) returns++;
                    else Grabs.Add((limb, hold));
                    last[(int)limb] = hold;
                });
                Fingerprint = print;
                Broken = broken;
                Returns = returns;
                var planned = new HashSet<(Limb, int)>(board.Moves.Where(move => move.Hold >= 0).Select(move => (move.Limb, move.Hold)));
                WrongGrabs = Enumerable.Range(0, Grabs.Count).Where(i => !planned.Contains(Grabs[i])).ToArray();
            }
        }
    }
}
