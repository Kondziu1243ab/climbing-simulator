using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// What the player should notice about the climber, as signals from 0 to 1. The picture, and later sound and vibration, only read them.
    /// Different things: a limb at its limit trembles, the limb to blame for it slips off its hold, a body without a reserve of balance
    /// sways, a body that turns away opens. A tired limb looks tired also when it is safe, and a body that is about to fall shakes as a whole.
    /// </summary>
    public sealed class ClimberFeedback
    {
        /// <summary>load / cap where the trembling starts, and where it is full.</summary>
        public const float TrembleFrom = 0.6f, TrembleTo = 1f;
        /// <summary>Part of the friction in use where a foot starts to slip.</summary>
        public const float SlipFrom = 0.9f;
        public const float SwayFrom = 0.03f, SwayTo = 0.15f;
        /// <summary>
        /// Energy where a limb starts to look tired, and where it cannot look worse. Above is the neutral zone: most of a climb.
        /// On vertical walls climbers fall already with 0.65-0.85, so the signal has to be clear there.
        /// </summary>
        public const float TiredFrom = 0.85f, TiredTo = 0.55f;
        public const float FreshSeconds = 0.25f;
        /// <summary>A lifted limb that still waits at its own hold falls loose in this time, and as soon as it goes somewhere it is back sooner.</summary>
        const float LooseSeconds = 0.25f, FirmSeconds = 0.1f;
        const float AtItsHold = 0.05f;
        const float SwayTime = 0.15f;
        /// <summary>One slide off the hold and back. Slowly off, quickly back.</summary>
        const float SlideSeconds = 0.8f, SlideOff = 0.75f, SlideSpeed = 8f;

        readonly float[] tremble = new float[4], tired = new float[4], fresh = new float[4], slip = new float[4], slide = new float[4], phase = new float[4], loose = new float[4];
        /// <summary>After a rescue it stays visible this long which limb had slipped.</summary>
        const float SlippedSeconds = 1.2f;

        readonly float[] slipped = new float[4];
        readonly Vector3[] slideWay = new Vector3[4];
        readonly bool[] hangs = new bool[4];
        int seenGrabs, seenSlips;

        /// <summary>How close this grip is to its limit. Comes and goes at once: players of Cairn complained about a delay both ways.</summary>
        public float Tremble(Limb limb) => tremble[(int)limb];
        /// <summary>How tired this limb is, whatever it does now. A tired limb can be safe, and a rested one can be at its limit.</summary>
        public float Tired(Limb limb) => tired[(int)limb];
        /// <summary>
        /// The player has lifted this limb but does not move it. Without a sign nobody sees that it carries nothing any more:
        /// it hovers right in front of its own hold.
        /// </summary>
        public float Loose(Limb limb) => loose[(int)limb];
        /// <summary>1 in the step in which the limb took its hold, then fades.</summary>
        public float Fresh(Limb limb) => fresh[(int)limb];
        /// <summary>
        /// This limb is the reason of the trouble. A foot: it is at the edge of friction, so it cannot take weight off trembling hands.
        /// A foot at the edge under calm hands is no trouble, so it shows nothing. A hand: no foot is to blame, so its hold is
        /// too weak or turned the wrong way.
        /// </summary>
        public float Slip(Limb limb) => slip[(int)limb];
        /// <summary>How far the slipping limb is off its hold now, from 0 to 1, and which way along the wall the load pulls it.</summary>
        public float Slide(Limb limb) => slide[(int)limb];
        public Vector3 SlideWay(Limb limb) => slideWay[(int)limb];
        /// <summary>1 when this limb did not hold and let go on its own. It fades after a rescue, and stays when the body falls.</summary>
        public float Slipped(Limb limb) => slipped[(int)limb];
        /// <summary>The limb has no hold and nobody moves it.</summary>
        public bool Hangs(Limb limb) => hangs[(int)limb];
        /// <summary>How little reserve of balance is left.</summary>
        public float Sway { get; private set; }
        /// <summary>Part of the grace that is gone. At 1 the climber falls. It comes back slowly, so it stays for a while after a rescue.</summary>
        public float Losing { get; private set; }
        /// <summary>The same, but only while the balance is missing: it stops in the step in which the climber holds on again.</summary>
        public float Shaking { get; private set; }
        /// <summary>How far the body has turned away from the wall like a door.</summary>
        public float Opening { get; private set; }

        /// <summary>Call after every step of the simulation.</summary>
        public void Step(ClimberSimulation climber, float dt)
        {
            bool grabbed = climber.GrabCount != seenGrabs;
            seenGrabs = climber.GrabCount;
            Limb? off = climber.SlipCount != seenSlips ? climber.LastSlip.Value.Limb : null;
            seenSlips = climber.SlipCount;
            for (int i = 0; i < 4; i++)
            {
                hangs[i] = climber.State((Limb)i) == LimbState.Free;
                if (off == (Limb)i) slipped[i] = 1f;
                else if (climber.Phase == ClimberPhase.Holding || climber.Phase == ClimberPhase.Returning) slipped[i] = Mathf.Max(0f, slipped[i] - dt / SlippedSeconds);
                tired[i] = SmoothStep(TiredFrom, TiredTo, climber.Energy((Limb)i));
                tremble[i] = SmoothStep(TrembleFrom, TrembleTo, climber.Use((Limb)i));
                // A rested thigh pushes the body up without shaking, however hard it works. Only a tired one shakes.
                if (climber.MuscleUse((Limb)i) >= climber.Use((Limb)i)) tremble[i] *= tired[i];
                bool waits = climber.State((Limb)i) == LimbState.Moving && climber.IsAtItsHold((Limb)i, AtItsHold);
                loose[i] = Mathf.MoveTowards(loose[i], waits ? 1f : 0f, dt / (waits ? LooseSeconds : FirmSeconds));
                fresh[i] = grabbed && climber.LastGrabbed == (Limb)i ? 1f : Mathf.Max(0f, fresh[i] - dt / FreshSeconds);
            }
            float hands = Mathf.Max(BlamesFeet(climber, Limb.LeftHand), BlamesFeet(climber, Limb.RightHand));
            for (int i = 2; i < 4; i++) slip[i] = hands * SmoothStep(SlipFrom, 1f, climber.Slip((Limb)i));
            for (int i = 0; i < 2; i++) slip[i] = Mathf.Max(0f, tremble[i] - Mathf.Max(slip[2], slip[3]));
            for (int i = 0; i < 4; i++) SlideLimb(i, climber.Force((Limb)i), dt);
            Sway = Mathf.Lerp(Sway, SmoothStep(SwayFrom, SwayTo, climber.Wobble), 1f - Mathf.Exp(-dt / SwayTime));
            Losing = climber.Phase == ClimberPhase.Slipping || climber.Phase == ClimberPhase.Falling ? 1f : Mathf.Clamp01(climber.GraceUsed / climber.Tuning.grace);
            Shaking = climber.Phase != ClimberPhase.Falling && climber.Residual > climber.Tuning.residualTolerance ? Losing : 0f;
            Opening = Mathf.Clamp01(Mathf.Abs(climber.Turn) / BodyMotion.MaxTurn);
        }

        void SlideLimb(int i, Vector3 force, float dt)
        {
            // Every trouble starts from the hold, so that the first thing to see is the limb going away.
            phase[i] = slip[i] > 0f ? Mathf.Repeat(phase[i] + dt / SlideSeconds, 1f) : 0f;
            float off = phase[i] < SlideOff ? phase[i] / SlideOff : (1f - phase[i]) / (1f - SlideOff);
            slide[i] = Mathf.MoveTowards(slide[i], slip[i] * off, SlideSpeed * dt);
            // The body pushes the hold the other way than the hold pushes the body.
            if (slip[i] > 0f) slideWay[i] = new Vector3(-force.x, -force.y - 0.05f, 0f).normalized;
        }

        /// <summary>A hand that trembles because of a bad angle has its own reason.</summary>
        float BlamesFeet(ClimberSimulation climber, Limb hand) => tremble[(int)hand] * SmoothStep(0.65f, 0.9f, climber.Quality(hand));

        static float SmoothStep(float from, float to, float value)
        {
            float t = Mathf.InverseLerp(from, to, value);
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>
    /// Tired shoulders, loose limbs, trembling, slipping, swaying and shaking for the picture only. The simulation knows nothing about it.
    /// Hands and feet stay on their holds, only the limb to blame slides off and comes back. It moves much more than the trembling limb,
    /// because the reason matters more than the suffering.
    /// </summary>
    public static class FeedbackMotion
    {
        /// <summary>Real muscles tremble by 2-6 mm. More looked like a fit, not like effort.</summary>
        public const float ElbowTremble = 0.006f, WristTremble = 0.003f;
        /// <summary>A foot slips visibly. A hand only creeps on its hold: a longer way looked like letting go.</summary>
        public const float HandSlide = 0.015f, FootSlide = 0.08f;
        public const float HipSway = 0.035f;
        /// <summary>How far the shoulder of a tired arm sinks. The arm above it gets straighter, as if it hung on its bones.</summary>
        public const float ShoulderDrop = 0.05f;
        /// <summary>How far a loose limb hangs off its hold: down and away from the wall.</summary>
        public static readonly Vector3 HandOff = new Vector3(0f, -0.12f, 0.08f), FootOff = new Vector3(0f, -0.06f, 0.08f);
        /// <summary>A tired forearm throbs like a pulse: slowly, so that nobody takes it for trembling, and never down to its normal look.</summary>
        public const float ThrobsPerSecond = 1.2f, LeastThrob = 0.35f;
        /// <summary>The last warning moves the whole body, much more than the trembling of one limb.</summary>
        public const float BodyShake = 0.014f;

        public static void Tire(SkeletonPose pose, ClimberFeedback feedback)
        {
            for (Limb hand = Limb.LeftHand; hand <= Limb.RightHand; hand++)
                if (feedback.Tired(hand) > 0f) pose.SinkShoulder(hand, ShoulderDrop * feedback.Tired(hand), feedback.Hangs(hand));
        }

        /// <summary>How much of the tired look there is at this moment. A colour that never changes was not noticed at all.</summary>
        public static float Throb(float tired, float time) => tired * Mathf.Lerp(LeastThrob, 1f, 0.5f + 0.5f * Wave(time, ThrobsPerSecond, 0f));

        public static void Loosen(SkeletonPose pose, ClimberFeedback feedback)
        {
            for (Limb limb = Limb.LeftHand; limb <= Limb.RightFoot; limb++)
                if (feedback.Loose(limb) > 0f) pose.ShiftTip(limb, (limb.IsHand() ? HandOff : FootOff) * feedback.Loose(limb));
        }

        public static void Shake(SkeletonPose pose, ClimberFeedback feedback, float time)
        {
            if (feedback.Shaking <= 0f) return;
            Vector3 Jolt(int seed) => Vector3.Scale(new Vector3(Wave(time, 6.3f, seed), Wave(time, 5.4f, seed + 1f), Wave(time, 7.1f, seed + 2f)), new Vector3(1f, 0.6f, 0.6f));
            float amount = BodyShake * feedback.Shaking;
            pose.ShiftBody(Jolt(0) * amount, Jolt(4) * amount, feedback.Hangs);
        }

        public static void Tremble(SkeletonPose pose, ClimberFeedback feedback, float time)
        {
            for (int i = 0; i < 4; i++)
            {
                float amount = feedback.Tremble((Limb)i);
                if (amount <= 0f) continue;
                // Faint at first and clear close to the limit. It also hides the flicker of a load that only touches the threshold.
                amount *= amount;
                pose.Middle[i] += Shake(time, i) * (ElbowTremble * amount);
                pose.End[i] += Shake(time + 0.031f, i + 4) * (WristTremble * amount);
            }
        }

        public static void Slip(SkeletonPose pose, ClimberFeedback feedback)
        {
            for (Limb limb = Limb.LeftHand; limb <= Limb.RightFoot; limb++)
                if (feedback.Slide(limb) > 0f)
                    pose.ShiftTip(limb, feedback.SlideWay(limb) * (feedback.Slide(limb) * (limb.IsHand() ? HandSlide : FootSlide)));
        }

        public static void Sway(SkeletonPose pose, ClimberFeedback feedback, float time)
        {
            if (feedback.Sway <= 0f) return;
            var hips = new Vector3(Wave(time, 0.6f, 0f), 0f, 0.4f * Wave(time, 0.45f, 1f)) * (HipSway * feedback.Sway);
            pose.ShiftBody(hips, hips * -0.3f, feedback.Hangs);     // the shoulders go the other way
        }

        // 8-10 times per second, on every axis a bit different, so that it does not look like a machine.
        static Vector3 Shake(float time, int seed) =>
            new Vector3(Wave(time, 9.1f, seed * 1.3f), Wave(time, 8.2f, seed * 2.1f + 1f), Wave(time, 9.8f, seed * 0.7f + 2f));

        static float Wave(float time, float perSecond, float phase) => Mathf.Sin(2f * Mathf.PI * perSecond * time + phase);
    }

    /// <summary>
    /// Trembling, a sunk shoulder and a loose limb are only in the picture, so the falling body does not have them.
    /// They fade out here, or the picture would jump when the body lets go.
    /// </summary>
    public sealed class FadeOut
    {
        const float Seconds = 0.3f;
        readonly SkeletonPose plain = new SkeletonPose(), drawn = new SkeletonPose();
        float since;

        /// <summary>On the wall, every frame: the pose without these movements and with them.</summary>
        public void Remember(SkeletonPose without, SkeletonPose with)
        {
            plain.CopyFrom(without);
            drawn.CopyFrom(with);
            since = 0f;
        }

        /// <summary>In a fall, every frame.</summary>
        public void Apply(SkeletonPose pose, float dt)
        {
            since += dt;
            pose.Shift(plain, drawn, 1f - Mathf.SmoothStep(0f, 1f, since / Seconds));
        }
    }
}
