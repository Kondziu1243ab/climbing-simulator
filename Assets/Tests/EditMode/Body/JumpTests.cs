using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static ClimbingSim.Core.Tests.TestClimb;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The jump: crouch, push, flight, catch (plan 3.12). The numbers come from jump_model.py and from people (docs/analiza/05-skok.md).</summary>
    [Category(Group.Body)]
    public class JumpTests
    {
        const float Hands = 1.5f, FullCrouch = 0.7f, Gravity = 9.81f;

        /// <summary>A place to stand and two holds above it.</summary>
        static List<HoldData> Gap(float rise, HoldKind from = HoldKind.Jug, HoldKind to = HoldKind.Jug, HoldKind foot = HoldKind.Foothold, float shift = 0f, float feet = 0.1f) => new[]
        {
            new HoldPlacement(from, -0.25f, Hands), new HoldPlacement(from, 0.25f, Hands), new HoldPlacement(foot, -0.2f, feet), new HoldPlacement(foot, 0.2f, feet),
            new HoldPlacement(to, shift - 0.25f, Hands + rise), new HoldPlacement(to, shift + 0.25f, Hands + rise)
        }.Select(hold => hold.ToData()).ToList();

        /// <summary>What happened between the release of the button and the end of the jump.</summary>
        sealed class Flight
        {
            public JumpChance Chance;
            /// <summary>Surprise: how much the jump differs from what the player saw one step before (m).</summary>
            public float Surprise, Spare, Crouched, PushSeconds, FeetOff = -1f, FlightSeconds, CatchSpeed, Highest, HandsForce, FeetForce, Missing, Elbow, Knee, Energy;
            /// <summary>What moved the body and did not come from a hold, summed up from the release to the catch (BW s).</summary>
            public Vector2 Given;
            public float Floating => Given.magnitude / Mathf.Max(Dt, PushSeconds + FlightSeconds);
            public bool LeftCaught, RightCaught;
            public string Damage;
            public ClimberSimulation Sim;
            public bool Caught => LeftCaught && RightCaught;

            public override string ToString() => $"{Chance} {Spare:F2} m, push {PushSeconds:F2} s (feet {FeetOff:F2}), {HandsForce:F2} + {FeetForce:F2} BW, flight {FlightSeconds:F2} s, " +
                $"caught {LeftCaught}/{RightCaught} at {CatchSpeed:F2} m/s, floating {Floating:F3}, missing {Missing:F3}, elbow {Elbow * 100f:F1} cm, knee {Knee * 100f:F1} cm, energy {Energy:F2}, {Sim.Fall}";
        }

        static ClimberSimulation Rest(List<HoldData> holds, ClimberTuning tuning = null, float overhang = 0f) => Create(holds, overhang, tuning: tuning ?? new ClimberTuning()).Wait(1.5f);

        static ClimberInput AimAt(ClimberSimulation sim, Vector2 point) => new ClimberInput
        {
            Jump = true, Move = sim.JumpPhase == JumpPhase.Crouch ? Vector2.ClampMagnitude((point - (Vector2)sim.JumpAim) * 10f, 1f) : Vector2.zero
        };

        static Flight Jump(List<HoldData> holds, ClimberTuning tuning = null, float crouch = FullCrouch, float overhang = 0f) =>
            Jump(Rest(holds, tuning, overhang), holds, (holds[4].Position + holds[holds.Count > 5 ? 5 : 4].Position) / 2f, crouch);

        static Flight Jump(ClimberSimulation sim, List<HoldData> holds, Vector2 aim, float crouch = FullCrouch, float after = 1f)
        {
            float stand = sim.Hips.y;
            for (int i = 0; i < Mathf.RoundToInt(crouch / Dt); i++) sim.Step(AimAt(sim, aim), Dt);
            var flight = new Flight { Chance = sim.JumpChance, Spare = sim.JumpSpare, Crouched = stand - sim.Hips.y, Sim = sim };
            float seen = sim.JumpSpare;
            var last = new SkeletonPose();
            for (int i = 0; i < Mathf.RoundToInt(after / Dt) || sim.JumpPhase != JumpPhase.None; i++)
            {
                Assert.That(i, Is.LessThan(1000), "a jump that never ends");
                JumpPhase before = sim.JumpPhase;
                Vector3 speed = sim.Velocity;
                last.CopyFrom(sim.Pose);
                sim.Step(default, Dt);
                if (i == 0) (flight.Chance, flight.Spare, flight.Surprise) = (sim.JumpChance, sim.JumpSpare, Mathf.Abs(sim.JumpSpare - seen));
                if (sim.Phase == ClimberPhase.Falling) break;
                Watch(flight, sim, holds, before, speed, last);
            }
            return flight;
        }

        static void Watch(Flight flight, ClimberSimulation sim, List<HoldData> holds, JumpPhase before, Vector3 speed, SkeletonPose last)
        {
            if (sim.JumpPhase == JumpPhase.Push || sim.JumpPhase == JumpPhase.Flight)
            {
                Vector3 forces = Vector3.zero;
                for (int i = 0; i < 4; i++) forces += sim.Force((Limb)i);
                // Along the wall only: away from it also the wall itself pushes, behind the leaning feet.
                flight.Given += (Vector2)((sim.Velocity - speed) / Gravity + (sim.Up - forces) * Dt);
                flight.Missing = Mathf.Max(flight.Missing, sim.Residual);
            }
            if (sim.JumpPhase == JumpPhase.Push)
            {
                flight.PushSeconds += Dt;
                float hands = sim.Force(Limb.LeftHand).y + sim.Force(Limb.RightHand).y, feet = sim.Force(Limb.LeftFoot).y + sim.Force(Limb.RightFoot).y;
                if (hands + feet > flight.HandsForce + flight.FeetForce) (flight.HandsForce, flight.FeetForce) = (hands, feet);
                if (flight.FeetOff < 0f && sim.State(Limb.LeftFoot) != LimbState.Planted && sim.State(Limb.RightFoot) != LimbState.Planted) flight.FeetOff = flight.PushSeconds;
            }
            if (sim.JumpPhase == JumpPhase.Flight) flight.FlightSeconds += Dt;
            if (before == JumpPhase.Flight && sim.JumpPhase != JumpPhase.Flight)
            {
                flight.CatchSpeed = sim.Velocity.y;
                flight.Energy = sim.Energy(Limb.LeftHand);
            }
            flight.Highest = Mathf.Max(flight.Highest, sim.Hips.y);
            flight.LeftCaught |= sim.HoldOf(Limb.LeftHand) >= 4 && sim.State(Limb.LeftHand) == LimbState.Planted;
            flight.RightCaught |= sim.HoldOf(Limb.RightHand) >= 4 && sim.State(Limb.RightHand) == LimbState.Planted;
            for (int i = 0; i < 4; i++)
            {
                float joint = Vector3.Distance(sim.Pose.Middle[i] - sim.Hips, last.Middle[i] - last.Hips);
                if (i < 2) flight.Elbow = Mathf.Max(flight.Elbow, joint);
                else flight.Knee = Mathf.Max(flight.Knee, joint);
            }
            flight.Damage ??= sim.Damage(holds);
        }

        [Test]
        public void SureJumpIsOneMetreLong()
        {
            float sure = 0f, barely = 0f;
            for (float rise = 0.8f; rise < 1.3f; rise += 0.02f)
            {
                Flight flight = Jump(Gap(rise));
                if (flight.Chance == JumpChance.Sure) sure = rise;
                if (flight.Caught) barely = rise;
            }
            TestContext.WriteLine($"sure {sure:F2} m, at best {barely:F2} m");
            Assert.That(sure, Is.InRange(0.95f, 1.05f));
            Assert.That(barely, Is.InRange(sure + 0.04f, sure + 0.12f));
        }

        [Test]
        public void NobodyJumpsFurtherThanThirtyPercentMore()
        {
            string all = "";
            foreach (float feet in new[] { 0.2f, 0.3f, 0.4f, 0.5f, 0.6f })
            {
                Flight flight = Jump(Gap(1.3f, feet: feet));
                all += $"feet {feet:F1}: {flight.Spare:F2}, ";
                Assert.That(flight.Caught, Is.False, $"feet at {feet:F1} m");
            }
            TestContext.WriteLine(all);
        }

        /// <summary>Hugues et al. 2025: hands 0.84, feet 1.57, and the feet leave after 72% of the push.</summary>
        [Test]
        public void LegsDoMostOfTheWorkAndLeaveFirst()
        {
            Flight flight = Jump(Gap(1f));
            TestContext.WriteLine(flight);
            Assert.That(flight.HandsForce, Is.InRange(0.7f, 1f));
            Assert.That(flight.FeetForce, Is.InRange(1.4f, 1.8f));
            Assert.That(flight.FeetOff / flight.PushSeconds, Is.InRange(0.6f, 0.85f));
            Assert.That(flight.PushSeconds, Is.InRange(0.3f, 0.55f));
        }

        [TestCase(HoldKind.Jug, 1f), TestCase(HoldKind.Edge, 1f), TestCase(HoldKind.Sloper, 0.6f), TestCase(HoldKind.Jug, 0.6f)]
        public void NothingFloats(HoldKind kind, float rise)
        {
            Flight flight = Jump(Gap(rise, kind));
            TestContext.WriteLine(flight);
            Assert.That(flight.Caught, Is.True);
            Assert.That(flight.Floating, Is.LessThan(0.03f));
            Assert.That(flight.Missing, Is.LessThan(0.08f), "no grace for the push");
            Assert.That(flight.Damage, Is.Null);
        }

        /// <summary>Just before the highest point the hands need the least (Fuss, Niegl 2010).</summary>
        [Test]
        public void HandsTakeTheHoldOnTheWayUp()
        {
            Flight flight = Jump(Gap(1f));
            TestContext.WriteLine(flight);
            Assert.That(flight.CatchSpeed, Is.InRange(0.1f, 1.5f));
            Assert.That(flight.FlightSeconds, Is.InRange(0.1f, 0.35f));
        }

        [Test]
        public void ShortCrouchAndTiredLimbsMakeAShorterJump()
        {
            float Spare(float crouch = FullCrouch, float energy = 1f, HoldKind foot = HoldKind.Foothold)
            {
                List<HoldData> holds = Gap(1f, foot: foot);
                ClimberSimulation sim = Rest(holds);
                for (int i = 0; i < 4; i++) sim.SetEnergy((Limb)i, energy);
                Flight flight = Jump(sim, holds, new Vector2(0f, Hands + 1f), crouch);
                TestContext.WriteLine($"crouch {crouch:F2} s, energy {energy:F1}, {foot}: {flight.Spare:F2} m, went down {flight.Crouched:F2} m");
                return flight.Spare;
            }
            float full = Spare();
            Assert.That(Spare(crouch: 0.25f), Is.LessThan(full - 0.1f));
            Assert.That(Spare(energy: 0.5f), Is.LessThan(full - 0.1f));
            Assert.That(Spare(foot: HoldKind.Smear), Is.LessThan(full));
        }

        [Test]
        public void RestedHandsHoldAndTiredOnesDoNot()
        {
            Flight Land(HoldKind kind, float energy)
            {
                List<HoldData> holds = Gap(0.9f, to: kind);
                ClimberSimulation sim = Rest(holds);
                sim.SetEnergy(Limb.LeftHand, energy);
                sim.SetEnergy(Limb.RightHand, energy);
                Flight flight = Jump(sim, holds, new Vector2(0f, Hands + 0.9f), after: 2f);
                TestContext.WriteLine($"{kind} {energy:F1}: {flight}");
                Assert.That(flight.Caught, Is.True, "every hold is taken for a moment");
                return flight;
            }
            foreach (HoldKind kind in new[] { HoldKind.Jug, HoldKind.Edge, HoldKind.PinchWide, HoldKind.SloperEasy, HoldKind.Sloper })
                Assert.That(Land(kind, 1f).Sim.Phase, Is.EqualTo(ClimberPhase.Holding), kind.ToString());
            Assert.That(Land(HoldKind.Pocket2, 1f).Sim.Fall, Is.Not.Null);
            Assert.That(Land(HoldKind.Jug, 0.7f).Sim.Phase, Is.EqualTo(ClimberPhase.Holding));
            foreach (HoldKind kind in new[] { HoldKind.Edge, HoldKind.SmallEdge, HoldKind.Sloper }) Assert.That(Land(kind, 0.6f).Sim.Fall, Is.Not.Null, kind.ToString());
        }

        /// <summary>The colour of the target is a promise, on every hold and at every distance.</summary>
        [Test]
        public void ColourOfTheTargetIsTrue()
        {
            var jumps = new List<(HoldKind from, HoldKind foot, float rise, float shift, float crouch)>();
            foreach (HoldKind from in new[] { HoldKind.Jug, HoldKind.Edge, HoldKind.Sloper })
                foreach (HoldKind foot in new[] { HoldKind.Foothold, HoldKind.Smear })
                    foreach ((float rise, float shift) in new[] { (0.6f, 0f), (0.8f, 0f), (0.95f, 0f), (1.08f, 0f), (1.2f, 0f), (0.8f, 0.4f), (0.4f, -0.7f) })
                        foreach (float crouch in new[] { 0.35f, FullCrouch }) jumps.Add((from, foot, rise, shift, crouch));
            string[] results = jumps.AsParallel().AsOrdered().Select(jump =>
            {
                List<HoldData> holds = Gap(jump.rise, jump.from, foot: jump.foot, shift: jump.shift);
                Flight flight = Jump(Rest(holds), holds, new Vector2(jump.shift, Hands + jump.rise), jump.crouch, 0.2f);
                bool right = flight.Damage == null && (flight.Surprise < 0.06f || flight.Spare < -1f) && flight.Chance switch
                {
                    JumpChance.Sure => flight.Caught,
                    JumpChance.TooFar => !flight.LeftCaught && !flight.RightCaught,
                    _ => true
                };
                return $"{(right ? "" : "WRONG ")}{jump}: {flight}, surprise {flight.Surprise:F2} {flight.Damage}";
            }).ToArray();
            TestContext.WriteLine(string.Join("\n", results));
            Assert.That(results.Where(result => result.StartsWith("WRONG")), Is.Empty);
            Assert.That(results.Count(result => result.Contains(": Sure")), Is.GreaterThan(15));
            Assert.That(results.Count(result => result.Contains(": TooFar")), Is.GreaterThan(15));
        }

        [Test]
        public void MissedJumpIsAFallWithItsOwnReason()
        {
            Flight flight = Jump(Gap(1.3f));
            Assert.That(flight.Chance, Is.EqualTo(JumpChance.TooFar));
            Assert.That(flight.Sim.Fall.Value.Reason, Is.EqualTo(FallReason.ShortJump));
            Assert.That(flight.Sim.Fall.Value.Limb, Is.Null);
            Assert.That(flight.Sim.JumpPhase, Is.EqualTo(JumpPhase.None));
        }

        /// <summary>Straight arms are the cheapest place. Without feet the body has nothing to push itself up with.</summary>
        [TestCase(HoldKind.Jug), TestCase(HoldKind.Edge)]
        public void BodyHangsStillAfterTheCatch(HoldKind kind)
        {
            ClimberSimulation sim = Jump(Gap(0.8f, to: kind)).Sim.Wait(2f);
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            for (int i = 0; i < 200; i++)
            {
                sim.Step(default, Dt);
                (low, high) = (Mathf.Min(low, sim.Hips.y), Mathf.Max(high, sim.Hips.y));
            }
            float arm = Vector3.Distance(sim.Tip(Limb.LeftHand), sim.Hips + BodyModel.Root(Limb.LeftHand));
            TestContext.WriteLine($"hips {low:F3}–{high:F3}, arm {arm:F2} of {BodyModel.ArmReach:F2} m, {sim.Phase}");
            Assert.That(sim.Phase, Is.EqualTo(ClimberPhase.Holding));
            Assert.That(high - low, Is.LessThan(0.01f));
            Assert.That(arm, Is.GreaterThan(0.97f * BodyModel.ArmReach));
        }

        /// <summary>A push that would not even lift the body off its holds is not a jump, so it costs nothing and ends without a fall.</summary>
        [Test]
        public void TooWeakToLeaveTheHoldsStandsUpAgain()
        {
            List<HoldData> holds = Gap(0.8f);
            ClimberSimulation sim = Rest(holds);
            Vector3 before = sim.Hips;
            for (int i = 0; i < 4; i++) sim.SetEnergy((Limb)i, 0.1f);
            Flight flight = Jump(sim, holds, new Vector2(0f, Hands + 0.8f), after: 2f);
            Assert.That(flight.Chance, Is.EqualTo(JumpChance.TooFar));
            Assert.That(sim.JumpCount, Is.Zero);
            Assert.That(sim.Phase, Is.EqualTo(ClimberPhase.Holding));
            Assert.That(Vector3.Distance(sim.Hips, before), Is.LessThan(0.05f));
        }

        [Test]
        public void WithoutATargetTheBodyStandsUpAgain()
        {
            List<HoldData> holds = Gap(1f);
            ClimberSimulation sim = Rest(holds);
            Vector3 before = sim.Hips;
            sim.Hold(new ClimberInput { Jump = true }, 60);
            Assert.That(sim.JumpPhase, Is.EqualTo(JumpPhase.Crouch));
            Assert.That(sim.JumpChance, Is.EqualTo(JumpChance.NoTarget));
            Assert.That(sim.Hips.y, Is.LessThan(before.y - 0.3f));
            sim.Wait(2f);
            Assert.That(sim.JumpCount, Is.Zero);
            Assert.That(Vector3.Distance(sim.Hips, before), Is.LessThan(0.03f));
            Assert.That(sim.GraceUsed, Is.Zero);
        }

        /// <summary>Only from both hands and a foot, and only when nothing is on its way. A button pressed too early waits for that.</summary>
        [Test]
        public void JumpNeedsBothHandsAndAFoot()
        {
            List<HoldData> holds = Gap(1f);
            ClimberSimulation sim = Rest(holds).Hold(LiftRightHand, 20);
            var early = new ClimberInput { Selected = Limb.RightHand, Jump = true };
            sim.Hold(early, 20);
            Assert.That(sim.JumpPhase, Is.EqualTo(JumpPhase.None));
            sim.Hold(new ClimberInput { Jump = true }, 30);
            Assert.That(sim.JumpPhase, Is.EqualTo(JumpPhase.Crouch), "the button is still held, so the crouch starts once the hand is back");
            sim.Step(LiftRightHand, Dt);
            Assert.That(sim.JumpPhase, Is.EqualTo(JumpPhase.None), "another button ends the crouch");
            Assert.That(sim.ActiveLimb, Is.EqualTo(Limb.RightHand), "and its limb moves at once");

            ClimberSimulation hanging = Create(holds, start: new[] { 0, 1, -1, -1 }).Wait(1f).Hold(new ClimberInput { Jump = true }, 30);
            Assert.That(hanging.JumpPhase, Is.EqualTo(JumpPhase.None), "no foot, no jump");
        }

        [TestCase(0.6f, 0.6f), TestCase(0.6f, -0.6f), TestCase(0.2f, 0.9f)]
        public void JumpAsideGetsThere(float rise, float shift)
        {
            Flight flight = Jump(Gap(rise, shift: shift));
            TestContext.WriteLine(flight);
            Assert.That(flight.Caught, Is.True);
            Assert.That(flight.Sim.Phase, Is.EqualTo(ClimberPhase.Holding));
            Assert.That(flight.Floating, Is.LessThan(0.03f));
        }

        [TestCase(HoldKind.Jug), TestCase(HoldKind.Edge)]
        public void BothHandsFitOnOneHold(HoldKind kind)
        {
            List<HoldData> holds = Gap(0.9f).Take(4).Append(new HoldPlacement(kind, 0f, Hands + 0.9f).ToData()).ToList();
            Flight flight = Jump(holds);
            TestContext.WriteLine(flight);
            Assert.That(flight.Caught, Is.True);
            Assert.That(flight.Sim.HoldOf(Limb.LeftHand), Is.EqualTo(4));
            Assert.That(flight.Sim.HoldOf(Limb.RightHand), Is.EqualTo(4));
        }

        /// <summary>A jump is paid by the hands: the higher, the more. Climbing on, the player has to feel it.</summary>
        [Test]
        public void HigherJumpCostsMore()
        {
            float far = 1f - Jump(Gap(1f)).Energy, near = 1f - Jump(Gap(0.6f)).Energy;
            TestContext.WriteLine($"1 m: {far:F2}, 0.6 m: {near:F2}");
            Assert.That(far, Is.InRange(0.3f, 0.5f));
            Assert.That(near, Is.LessThan(far - 0.05f));
        }

        [Test]
        public void ArmsAndLegsDoNotTwitch()
        {
            foreach (float rise in new[] { 0.6f, 0.8f, 1f })
            {
                Flight flight = Jump(Gap(rise));
                TestContext.WriteLine(flight);
                // A hand thrown up at 5 m/s moves 5 cm per step, and the elbow of an arm that gets straight up to twice as much.
                Assert.That(flight.Elbow, Is.LessThan(0.1f), $"{rise:F1} m");
                Assert.That(flight.Knee, Is.LessThan(0.06f), $"{rise:F1} m");
            }
        }

        [Test]
        public void SameInputGivesTheSameJump()
        {
            Vector3 End()
            {
                List<HoldData> holds = Gap(0.9f, shift: 0.2f);
                return Jump(holds, crouch: 0.43f).Sim.Hips;
            }
            Assert.That(End(), Is.EqualTo(End()));
        }
    }
}
