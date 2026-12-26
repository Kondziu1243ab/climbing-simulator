using System.Collections.Generic;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>A hold in wall space.</summary>
    public struct HoldData
    {
        public Vector3 Position;
        /// <summary>Which way it pushes a hand. A foot: see DirectionFor.</summary>
        public Vector3 Direction;
        public float Friction;
        /// <summary>The largest force of one hand and of one foot, in body weights. Zero: this hold is not for it.</summary>
        public float HandCapacity, FootCapacity;
        /// <summary>Wide enough for both hands next to each other.</summary>
        public bool TwoHands;
        /// <summary>A block held between the thumb and the fingers. It has no top and no bottom.</summary>
        public bool Squeezed;

        public readonly float Capacity(Limb limb) => limb.IsHand() ? HandCapacity : FootCapacity;
        public readonly bool IsFor(Limb limb) => Capacity(limb) > 0f;

        /// <summary>
        /// Fingers hook behind the edge, towards the wall. A shoe stands on the hold and leans its toes against the wall, which pushes it off.
        /// A squeezed block pushes up whichever way it is screwed on, and away from the body when it lies flat.
        /// </summary>
        public readonly Vector3 DirectionFor(Limb limb)
        {
            Vector3 way = Squeezed && Direction.y + 0.01f * limb.Side() * Direction.x < 0f ? -Direction : Direction;
            return limb.IsHand() ? way : new Vector3(way.x, way.y, Mathf.Abs(way.z));
        }
    }

    public struct ClimberInput
    {
        /// <summary>Left stick in wall space: x right, y up.</summary>
        public Vector2 Move;
        /// <summary>Limb whose button is held, or null.</summary>
        public Limb? Selected;
        /// <summary>The button of the jump is held: the body crouches. It jumps when the button goes up.</summary>
        public bool Jump;
        /// <summary>Lets go with everything at once, for tests of the fall.</summary>
        public bool LetGo;
    }

    /// <summary>Free: holds nothing and hangs from the body.</summary>
    public enum LimbState { Planted, Moving, Placing, Free }

    /// <summary>
    /// The climber on the wall, without MonoBehaviour. This class only sets the order of a step and shows the result:
    /// LimbControl (input, hold choice), HipPlanner and BodyMotion (pose), Balance (forces), JumpControl (a jump). They share a ClimberBody.
    /// Limbs get tired (Fatigue). An unbalanced body sags and swings, and when its grace is gone it falls (FallJudge).
    /// A rope catches it, and it goes back to its last good holds (Comeback).
    /// </summary>
    public sealed class ClimberSimulation
    {
        readonly ClimberBody body;
        readonly LimbControl limbs;
        readonly Balance balance;
        readonly HipPlanner planner;
        readonly BodyMotion motion;
        readonly FallJudge falls;
        readonly JumpControl jump;
        readonly Comeback comeback;

        public ClimberTuning Tuning => body.Tuning;
        /// <summary>Direction opposite to gravity in wall space. Tilts for overhangs.</summary>
        public Vector3 Up => body.Up;
        public SkeletonPose Pose => body.Pose;

        public Vector3 Hips => body.Hips;
        public Vector3 HipsTarget => motion.HipsTarget;
        public Vector3 Velocity => body.Velocity;
        /// <summary>Turn of the whole body around its long axis in degrees. Below zero the right side leaves the wall.</summary>
        public float Turn => motion.Turn;
        public Limb? ActiveLimb => body.ActiveLimb < 0 ? (Limb?)null : (Limb)body.ActiveLimb;
        /// <summary>Where the stick points. May run ahead of the limb when the body has to follow.</summary>
        public Vector3 Aim => body.Aim;
        /// <summary>Hold that will be taken when the button is released, or -1.</summary>
        public int Candidate => limbs.Candidate;
        /// <summary>How well the candidate suits the present position of the body.</summary>
        public float CandidateQuality => limbs.CandidateQuality;
        /// <summary>Hold near the aim that the body cannot reach yet, or -1.</summary>
        public int OutOfReach => limbs.OutOfReach;
        public float Residual => balance.Residual;
        public float Wobble => balance.Wobble;
        /// <summary>Increases every time a limb takes a new hold.</summary>
        public int GrabCount => limbs.GrabCount;
        public Limb LastGrabbed => limbs.LastGrabbed;

        public LimbState State(Limb limb) => body.Limbs[(int)limb].State;
        public int HoldOf(Limb limb) => body.Limbs[(int)limb].Hold;
        /// <summary>The player still points at the hold that the limb in the air comes from.</summary>
        public bool IsAtItsHold(Limb limb, float within)
        {
            LimbData data = body.Limbs[(int)limb];
            return ActiveLimb == limb && data.Hold >= 0 && ((Vector2)(body.Aim - body.GripPoint(data, data.Hold))).magnitude < within;
        }
        /// <summary>Palm or toes in wall space.</summary>
        public Vector3 Tip(Limb limb) => body.Limbs[(int)limb].Tip;
        public Vector3 Force(Limb limb) => body.Limbs[(int)limb].Force;
        public float Quality(Limb limb) => body.Limbs[(int)limb].Quality;
        /// <summary>load / cap: how close this grip is to its limit right now.</summary>
        public float Use(Limb limb) => body.Limbs[(int)limb].Use;
        /// <summary>How close the thigh of this leg is to its limit. The rest of Use is the foothold.</summary>
        public float MuscleUse(Limb limb) => body.Limbs[(int)limb].MuscleUse;
        /// <summary>From 1 (rested) to 0 (empty). A tired limb is weaker, so its Use grows under the same load.</summary>
        public float Energy(Limb limb) => body.Limbs[(int)limb].Energy;
        /// <summary>For tests and films that begin with a tired climber.</summary>
        public void SetEnergy(Limb limb, float energy) => body.Limbs[(int)limb].Energy = Mathf.Clamp01(energy);
        /// <summary>Part of its strength that the grip already has: a hold taken a moment ago is not firm yet. 1 is a settled grip.</summary>
        public float Grip(Limb limb) => body.Limbs[(int)limb].Grip;
        /// <summary>Seconds without balance that are gone, up to the grace of the tuning. They come back slowly.</summary>
        public float GraceUsed => balance.GraceUsed;
        public ClimberPhase Phase => falls.Phase;
        /// <summary>The last limb that let go on its own and why, or null. SlipCount increases every time.</summary>
        public FallReport? LastSlip => falls.LastSlip;
        public int SlipCount => falls.SlipCount;
        /// <summary>Why the climber fell, or null. Only until the climber holds on again. FallCount increases every time.</summary>
        public FallReport? Fall => falls.Fall;
        public int FallCount => falls.Count;
        /// <summary>Height over the ground at which the rope stops the hips in this fall.</summary>
        public float RopeStop => comeback.Stop;
        /// <summary>How far the way back to the wall is, from 0 to 1. The limbs are on their holds from the start of it: the picture comes after them.</summary>
        public float WayBack => Phase == ClimberPhase.Returning ? comeback.Part(Tuning.returnSeconds) : 1f;
        public JumpPhase JumpPhase => jump.Phase;
        /// <summary>Where the stick points during the crouch.</summary>
        public Vector3 JumpAim => jump.Aim;
        /// <summary>Hold that this hand will jump to, or -1.</summary>
        public int JumpTarget(Limb hand) => jump.Target(hand);
        /// <summary>Whether a jump right now would get there. JumpSpare: how much higher than necessary, in metres.</summary>
        public JumpChance JumpChance => jump.Chance;
        public float JumpSpare => jump.Spare;
        /// <summary>Increases with every jump.</summary>
        public int JumpCount => jump.Count;
        /// <summary>How close the force is to the edge of friction. At 1 the limb is about to slip.</summary>
        public float Slip(Limb limb) => body.Limbs[(int)limb].Slip;

        /// <param name="startHolds">Left hand, right hand, left foot, right foot. -1 for a limb that holds nothing.</param>
        public ClimberSimulation(IReadOnlyList<HoldData> holds, int[] startHolds, Vector3 up, ClimberTuning tuning)
        {
            body = new ClimberBody(holds, up, tuning);
            body.Hips = FirstHips(startHolds);
            limbs = new LimbControl(body);
            balance = new Balance(body);
            planner = new HipPlanner(body, balance);
            motion = new BodyMotion(body, planner, balance);
            falls = new FallJudge(body, limbs, balance);
            jump = new JumpControl(body, limbs, motion, planner, balance, falls);

            // A body that has just let go with one side is out of balance and has to find it in front of the player.
            if (body.PlantedMask == 0b1111)
                for (int i = 0; i < 40; i++) planner.Search();
            motion.Settle();
            balance.Solve(Vector3.zero, false);
            comeback = new Comeback(body, balance);
        }

        /// <summary>Puts the limbs on their holds and the hips in the middle, below the hands and above the feet.</summary>
        Vector3 FirstHips(int[] startHolds)
        {
            Vector3 middle = Vector3.zero;
            int held = 0;
            body.StandOn(startHolds);
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.Hold < 0) continue;
                bool hand = limb.Id.IsHand();
                middle += limb.Tip + new Vector3((hand ? -0.25f : -0.2f) * limb.Id.Side(), hand ? -0.86f : 0.54f, 0f);
                held++;
            }
            middle /= held;
            middle.z = 0.3f;
            return body.ClampToReach(middle);
        }

        public void Step(in ClimberInput input, float dt)
        {
            switch (Phase)
            {
                case ClimberPhase.Falling:
                    HangOnTheRope(dt);
                    return;
                case ClimberPhase.Returning:
                    // The body finds its balance on the holds before the player gets it back. A button pressed early works right after that.
                    jump.Listen(new ClimberInput { Jump = input.Jump }, dt);
                    Climb(default, dt);
                    if (comeback.IsOver(Tuning.returnSeconds, dt)) falls.HoldOn();
                    return;
            }
            if (input.LetGo) falls.LetGo();
            else
            {
                jump.Listen(input, dt);
                if (jump.Moves) jump.Move(dt);
                else
                {
                    Climb(input, dt);
                    balance.Spend(dt);
                    falls.Step();
                }
            }
            if (Phase == ClimberPhase.Falling)
            {
                jump.Stop();
                comeback.Begin();
            }
            else comeback.Remember();
        }

        void HangOnTheRope(float dt)
        {
            motion.Fall(dt, Tuning.rope ? RopeStop : float.NegativeInfinity);
            limbs.Trail(dt);
            motion.BuildPose(dt);
            if (!Tuning.rope || !comeback.IsOver(Tuning.fallSeconds, dt)) return;
            comeback.StandThere();
            planner.StartFrom(body.Hips);
            motion.Settle();
            balance.InTheAir();         // nothing of the time before the fall counts any more
            balance.LeaveGrace(Tuning.grace);
            balance.Solve(Vector3.zero, false);
            falls.GetBack();
        }

        /// <summary>One step on the wall: limbs, body, forces.</summary>
        void Climb(in ClimberInput input, float dt)
        {
            bool crouching = jump.Phase == JumpPhase.Crouch;
            limbs.Select(input.Selected);
            limbs.Move(input.Move, dt);
            if (body.ContactMask != balance.SolvedMask) balance.Solve(motion.Push, false);  // the search needs forces of the current limbs
            if (crouching) motion.Crouch(jump.Place, dt);
            else
            {
                planner.Search();
                planner.Search();
                motion.Move(input, dt);
            }
            motion.BuildPose(dt);
            balance.Solve(motion.Push, true);
        }
    }
}
