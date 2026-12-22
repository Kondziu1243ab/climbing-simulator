using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// What the player should notice about the climber, as signals from 0 to 1. The picture, and later sound and vibration, only read them.
    /// Different things: a limb at its limit trembles, a foot that cannot help it slips, a body without a reserve of balance sways,
    /// a body that turns away opens.
    /// </summary>
    public sealed class ClimberFeedback
    {
        /// <summary>load / cap where the trembling starts, and where it is full.</summary>
        public const float TrembleFrom = 0.6f, TrembleTo = 1f;
        /// <summary>Part of the friction in use where a foot starts to slip.</summary>
        public const float SlipFrom = 0.9f;
        public const float SwayFrom = 0.03f, SwayTo = 0.15f;
        public const float FreshSeconds = 0.25f;
        const float SwayTime = 0.15f;

        readonly float[] tremble = new float[4], fresh = new float[4], slip = new float[2];
        int seenGrabs;

        /// <summary>How close this grip is to its limit. Comes and goes at once: players of Cairn complained about a delay both ways.</summary>
        public float Tremble(Limb limb) => tremble[(int)limb];
        /// <summary>1 in the step in which the limb took its hold, then fades.</summary>
        public float Fresh(Limb limb) => fresh[(int)limb];
        /// <summary>
        /// The reason of trembling hands: this foot is at the edge of friction, so it cannot take more weight.
        /// A foot at the edge under calm hands is no trouble, so it shows nothing.
        /// </summary>
        public float Slip(Limb limb) => limb.IsHand() ? 0f : slip[(int)limb - 2];
        /// <summary>How little reserve of balance is left.</summary>
        public float Sway { get; private set; }
        /// <summary>How far the body has turned away from the wall like a door.</summary>
        public float Opening { get; private set; }

        /// <summary>Call after every step of the simulation.</summary>
        public void Step(ClimberSimulation climber, float dt)
        {
            bool grabbed = climber.GrabCount != seenGrabs;
            seenGrabs = climber.GrabCount;
            for (int i = 0; i < 4; i++)
            {
                tremble[i] = SmoothStep(TrembleFrom, TrembleTo, climber.Use((Limb)i));
                fresh[i] = grabbed && climber.LastGrabbed == (Limb)i ? 1f : Mathf.Max(0f, fresh[i] - dt / FreshSeconds);
            }
            float hands = Mathf.Max(BlamesFeet(climber, Limb.LeftHand), BlamesFeet(climber, Limb.RightHand));
            for (int i = 0; i < 2; i++)
                slip[i] = hands * SmoothStep(SlipFrom, 1f, climber.Slip((Limb)(i + 2)));
            Sway = Mathf.Lerp(Sway, SmoothStep(SwayFrom, SwayTo, climber.Wobble), 1f - Mathf.Exp(-dt / SwayTime));
            Opening = Mathf.Clamp01(Mathf.Abs(climber.Turn) / BodyMotion.MaxTurn);
        }

        /// <summary>A hand that trembles because of a bad angle has its own reason, and the red hold shows it.</summary>
        float BlamesFeet(ClimberSimulation climber, Limb hand) => tremble[(int)hand] * SmoothStep(0.5f, 0.8f, climber.Quality(hand));

        static float SmoothStep(float from, float to, float value)
        {
            float t = Mathf.InverseLerp(from, to, value);
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>
    /// Trembling, slipping and swaying for the picture only. The simulation knows nothing about it.
    /// Hands and feet stay on their holds, only a slipping foot scrapes down and steps back.
    /// Real muscles tremble by 2-6 mm, which is one or two pixels in the game, so here it is more.
    /// </summary>
    public static class FeedbackMotion
    {
        public const float ElbowTremble = 0.02f, WristTremble = 0.009f, HipSway = 0.035f, FootSlip = 0.03f;
        const float SlipsPerSecond = 2.2f;

        public static void Tremble(SkeletonPose pose, ClimberFeedback feedback, float time)
        {
            for (int i = 0; i < 4; i++)
            {
                float amount = feedback.Tremble((Limb)i);
                if (amount <= 0f) continue;
                pose.Middle[i] += Shake(time, i) * (ElbowTremble * amount);
                pose.End[i] += Shake(time + 0.031f, i + 4) * (WristTremble * amount);
            }
        }

        public static void Slip(SkeletonPose pose, ClimberFeedback feedback, float time)
        {
            for (int i = 2; i < 4; i++)
            {
                float amount = feedback.Slip((Limb)i);
                if (amount <= 0f) continue;
                // Slowly down, quickly back up. The feet take turns.
                float phase = Mathf.Repeat(time * SlipsPerSecond + 0.5f * i, 1f);
                float down = phase < 0.8f ? phase / 0.8f : (1f - phase) / 0.2f;
                Vector3 slide = Vector3.down * (FootSlip * amount * down);
                pose.Tip[i] += slide;
                pose.End[i] += slide;
                pose.Middle[i] += slide / 2f;
            }
        }

        public static void Sway(SkeletonPose pose, ClimberFeedback feedback, float time)
        {
            if (feedback.Sway <= 0f) return;
            var hips = new Vector3(Wave(time, 0.6f, 0f), 0f, 0.4f * Wave(time, 0.45f, 1f)) * (HipSway * feedback.Sway);
            pose.ShiftBody(hips, hips * -0.3f);     // the shoulders go the other way
        }

        // 8-10 times per second, on every axis a bit different, so that it does not look like a machine.
        static Vector3 Shake(float time, int seed) =>
            new Vector3(Wave(time, 9.1f, seed * 1.3f), Wave(time, 8.2f, seed * 2.1f + 1f), Wave(time, 9.8f, seed * 0.7f + 2f));

        static float Wave(float time, float perSecond, float phase) => Mathf.Sin(2f * Mathf.PI * perSecond * time + phase);
    }
}
