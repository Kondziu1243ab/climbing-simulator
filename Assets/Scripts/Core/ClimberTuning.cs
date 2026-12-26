using System;

namespace ClimbingSim.Core
{
    /// <summary>Everything we tune on the pad. Starting values are ours, not Cairn's.</summary>
    [Serializable]
    public sealed class ClimberTuning
    {
        // Selected limb
        public float limbSpeed = 1.3f;
        public float magnetRadius = 0.12f;
        public float aimLead = 0.25f;
        public float placeSpeed = 4f;

        // Body weight
        public float bodyResponse = 7f;
        public float strainedResponse = 4f;
        public float damping = 0.9f;
        public float unstableDamping = 0.3f;
        /// <summary>A faster body would throw itself off weak holds.</summary>
        public float maxAcceleration = 3f;
        /// <summary>Balance (BW) that a push of the body may cost. It has to stay below the tolerance, or the body throws itself off.</summary>
        public float pushLimit = 0.06f;
        public float reactionTime = 0.12f;
        public float sag = 0.05f;
        public float torsoSwing = 1f;
        /// <summary>Degrees of body turn for one BW·m of moment above the tolerance (the barn door).</summary>
        public float turnGain = 900f;
        /// <summary>Degrees of body turn towards the wall when a hand reaches as far as it can.</summary>
        public float reachTurn = 10f;

        // Hips on the stick: open design question, so it can be switched off.
        public bool hipStick = true;
        public float hipRange = 0.20f;

        // Pose search
        /// <summary>How much the hips look for balance and rest on their own. At 0 they only follow the reaching limb.</summary>
        public float hipAssist = 1f;
        public float residualWeight = 20f;
        public float reachWeight = 1000f;
        /// <summary>
        /// What a bent leg costs under load. It counts the same with a hand in the air, because that is when the legs push the body up.
        /// Without it the climber brings one bent leg next to the other and walks like a spider.
        /// </summary>
        public float legEffort = 2f;
        /// <summary>What a bent arm costs as its hold gets to the limit. Without it a hand with the whole body on it stays bent as if it held nothing.
        /// Without a foot on the wall it always counts: nobody hangs on bent arms.</summary>
        public float armEffort = 1f;
        /// <summary>A hand closer to its shoulder than this leaves no room for the elbow (m).</summary>
        public float armRoom = 0.36f;
        public float armRoomWeight = 10f;
        /// <summary>Hips closer to the wall than this press the elbows into the wall or up over the shoulders (m).</summary>
        public float wallRoom = 0.30f;
        public float wallRoomWeight = 15f;
        /// <summary>How much a body gets ready to let go of any one limb. A limb on its way to a hold counts as if it already held it.</summary>
        public float readyWeight = 8f;
        /// <summary>On hard holds the hips do not hang lower than they have to, because one arm could not lift them again.</summary>
        public float heightWeight = 1.2f;
        // Fatigue. The formula and the numbers come from fatigue_model.py (GAME).
        public bool fatigue = true;
        /// <summary>Part of the strength of a grip that a limb can give forever. Below it the limb rests.</summary>
        public float criticalLoad = 0.35f;
        /// <summary>Seconds that a rested limb lasts with the full strength above the critical load.</summary>
        public float reserve = 6f;
        /// <summary>How much faster the reserve comes back than it goes away, the same distance from the critical load.
        /// With this number a hand rests on jugs as long as it got tired on slopers.</summary>
        public float recovery = 1.4f;
        /// <summary>The largest moment of one knee (BW·m): 2.8-3.2 Nm/kg, Sarabon et al. 2021. Lower, and a crouch gets tiring sooner.</summary>
        public float kneeStrength = 0.3f;

        // Jump. The formulas and the numbers come from jump_model.py.
        /// <summary>Speed (m/s) at which the muscles do not push any more. With 13 people jump as far as measured, with 10 a sure jump is one metre long.</summary>
        public float jumpSpeed = 10f;
        /// <summary>How much higher than necessary a jump goes when it can (m). The hands then take the hold just before the highest point.</summary>
        public float jumpSpare = 0.1f;
        /// <summary>Energy of both hands that a jump of one metre costs.</summary>
        public float jumpCost = 0.4f;
        public float jumpAimSpeed = 2.2f;
        /// <summary>Holds this close to the aim of a jump count (m).</summary>
        public float jumpMagnet = 0.35f;
        public float crouchAcceleration = 7f;

        // Haste. The same as in test_boards.py.
        /// <summary>Part of its strength that a hold gives in the moment it is taken. 1 switches fresh grips off.</summary>
        public float gripStart = 0.4f;
        /// <summary>Seconds until a fresh grip has its full strength.</summary>
        public float gripTime = 0.3f;
        /// <summary>Seconds without balance that the climber survives. A bigger lack uses them up faster.</summary>
        public float grace = 0.8f;
        /// <summary>But at most this many times faster: half a second is left even after the worst mistake. Lower, and haste costs nothing.</summary>
        public float graceSpeed = 1.5f;
        /// <summary>How fast the grace comes back, compared with how fast it goes.</summary>
        public float graceReturn = 0.25f;

        /// <summary>Without it an unbalanced body only sags and swings, so a board can be looked at to its end.</summary>
        public bool canFall = true;
        /// <summary>When the grace is gone, the most loaded limb slips first and leaves a last chance. Without it the whole body falls at once.</summary>
        public bool limbSlips = true;
        /// <summary>Grace that is left after this limb has slipped.</summary>
        public float lastChance = 0.45f;

        // After a fall. Together always the same time, or the race would not be fair.
        /// <summary>A rope catches the climber, who then goes on from the last good holds. Without it the fall ends the climb.</summary>
        public bool rope = true;
        /// <summary>Seconds from letting go until the climber reaches for the wall, and until all limbs are there.</summary>
        public float fallSeconds = 1.3f, returnSeconds = 1.2f;
        /// <summary>Every limb has at least this much energy then. More, and letting go would be a quicker rest than a rest on good holds.</summary>
        public float energyAfterFall = 0.2f;

        /// <summary>Missing balance (BW) that still counts as holding on.</summary>
        public float residualTolerance = 0.08f;
    }
}
