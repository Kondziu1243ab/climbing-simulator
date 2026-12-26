using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// Crouch: the button is held, the body goes down and the stick aims. Push: still on the holds. Flight: nothing holds the body.
    /// Catch: a hand has its hold, and the body still goes up a bit, so for a moment it weighs nothing.
    /// </summary>
    public enum JumpPhase { None, Crouch, Push, Flight, Catch }

    /// <summary>What the player sees before the jump. Sure: the hands get there with something to spare.</summary>
    public enum JumpChance { NoTarget, TooFar, Barely, Sure }

    /// <summary>
    /// A jump from both hands and at least one foot to higher holds: the only move in which more than one limb is in the air (concern C4).
    /// Hold the button, aim, let go. The hands take the holds on their own, but only if they really get there.
    /// Leap has the physics, this class has the order of things and the choice of the holds.
    /// </summary>
    sealed class JumpControl
    {
        /// <summary>From the hip to the tip of the shoe in the deepest crouch, and hips from the wall (m).</summary>
        const float DeepestKnee = 0.45f, FromTheWall = 0.3f;
        /// <summary>The hands aim beside the aim, each on its side (m).</summary>
        const float HandAside = 0.2f;
        /// <summary>The aim goes at most this far from the hands (m).</summary>
        const float FarthestAim = 1.6f;
        /// <summary>Two holds are worth more than a better one for a single hand, and two places more than one shared hold.</summary>
        const float OneHandPenalty = 1f, SharedPenalty = 0.5f;
        /// <summary>A jump does not go down (m below the hands).</summary>
        const float LowestTarget = 0.3f;
        /// <summary>How fast the hands pay for the jump (energy per second).</summary>
        const float PaySpeed = 1.5f;
        /// <summary>Spare height (m) from which a jump is sure. A bit less than what the jump aims for.</summary>
        const float SureFrom = 0.08f;

        readonly ClimberBody body;
        readonly LimbControl limbs;
        readonly BodyMotion motion;
        readonly HipPlanner planner;
        readonly Balance balance;
        readonly FallJudge falls;
        readonly Leap leap;
        readonly int[] targets = { -1, -1 };
        Leap.Progress progress;
        bool held, wanted;
        int place;
        float debt;
        Vector3 origin;

        public JumpPhase Phase { get; private set; }
        /// <summary>Where the stick points during the crouch.</summary>
        public Vector3 Aim { get; private set; }
        /// <summary>How much higher than necessary the hands would get with a jump right now (m).</summary>
        public float Spare { get; private set; }
        public int Count { get; private set; }
        /// <summary>Where the hips go in the crouch.</summary>
        public Vector3 Place { get; private set; }

        /// <summary>The body is in the hands of the jump and not of the ordinary step.</summary>
        public bool Moves => Phase >= JumpPhase.Push;

        /// <summary>One hand seldom holds the whole body, so a jump for one hand is never sure.</summary>
        public JumpChance Chance => targets[0] < 0 && targets[1] < 0 ? JumpChance.NoTarget
            : Spare < 0f ? JumpChance.TooFar : Spare >= SureFrom && targets[0] >= 0 && targets[1] >= 0 ? JumpChance.Sure : JumpChance.Barely;

        public int Target(Limb hand) => Phase == JumpPhase.None || !hand.IsHand() ? -1 : targets[(int)hand];

        public JumpControl(ClimberBody body, LimbControl limbs, BodyMotion motion, HipPlanner planner, Balance balance, FallJudge falls)
        {
            this.body = body;
            this.limbs = limbs;
            this.motion = motion;
            this.planner = planner;
            this.balance = balance;
            this.falls = falls;
            leap = new Leap(body);
        }

        /// <summary>The body has fallen off, and nothing of this jump is left.</summary>
        public void Stop()
        {
            Phase = JumpPhase.None;
            wanted = false;
            debt = 0f;
        }

        /// <summary>The button and the stick. Call at the beginning of every step.</summary>
        public void Listen(in ClimberInput input, float dt)
        {
            // Pressed too early, the crouch starts on its own as soon as the last limb holds.
            wanted = input.Jump && (wanted || !held);
            held = input.Jump;
            if (Phase == JumpPhase.None && wanted && CanStart(input)) Begin();
            if (Phase != JumpPhase.Crouch) return;
            if (falls.Phase != ClimberPhase.Holding || input.Selected.HasValue)
            {
                Phase = JumpPhase.None;
                return;
            }
            Vector3 way = Aim + new Vector3(input.Move.x, input.Move.y, 0f) * (body.Tuning.jumpAimSpeed * dt) - origin;
            Aim = origin + Vector3.ClampMagnitude(way, FarthestAim);
            FindTargets();
            bool any = targets[0] >= 0 || targets[1] >= 0;
            if (input.Jump)
            {
                leap.Measure(place = (place + 1) % Leap.Places);
                if (any) Spare = leap.Look(body.Hips, body.Velocity, 2).Spare;
                return;
            }
            Phase = JumpPhase.None;
            if (any) PushOff();
        }

        bool CanStart(in ClimberInput input)
        {
            if (falls.Phase != ClimberPhase.Holding || input.Selected.HasValue || body.ActiveLimb >= 0 || !body.HandsPlanted) return false;
            bool stands = false;
            foreach (LimbData limb in body.Limbs)
            {
                if (limb.State == LimbState.Placing) return false;
                stands |= !limb.Id.IsHand() && limb.State == LimbState.Planted;
            }
            return stands;
        }

        void Begin()
        {
            Phase = JumpPhase.Crouch;
            wanted = false;
            targets[0] = targets[1] = -1;
            Spare = 0f;
            origin = (body.Limbs[0].Tip + body.Limbs[1].Tip) / 2f;
            origin.z = 0f;
            Aim = origin;
            Place = Lowest();
            leap.Begin(Place, body.Tuning.fatigue ? body.Tuning.jumpCost : 0f);
        }

        /// <summary>As low as the straight arms and the bent knees allow.</summary>
        Vector3 Lowest()
        {
            Vector3 place = planner.Plan;
            place.z = FromTheWall;
            float low = float.NegativeInfinity;
            for (int i = 2; i < 4; i++)
            {
                LimbData foot = body.Limbs[i];
                if (foot.State != LimbState.Planted) continue;
                Vector3 aside = place + BodyModel.Root(foot.Id) - foot.Tip;
                low = Mathf.Max(low, foot.Tip.y + Mathf.Sqrt(Mathf.Max(0f, DeepestKnee * DeepestKnee - aside.x * aside.x - aside.z * aside.z)));
            }
            place.y = Mathf.Min(place.y, low);
            return body.ClampToReach(place);
        }

        /// <summary>The best pair of holds around the aim. The magnet is bigger than for a single limb: nobody aims that well in a jump.</summary>
        void FindTargets()
        {
            float magnet = body.Tuning.jumpMagnet, best = float.PositiveInfinity;
            targets[0] = targets[1] = -1;
            for (int l = -1; l < body.Holds.Count; l++)
            {
                if (l >= 0 && !IsNear(l, Limb.LeftHand, magnet)) continue;
                float left = l < 0 ? OneHandPenalty : Score(l, Limb.LeftHand, magnet);
                for (int r = -1; r < body.Holds.Count; r++)
                {
                    if (l < 0 && r < 0 || r >= 0 && !IsNear(r, Limb.RightHand, magnet)) continue;
                    if (l >= 0 && r >= 0 && !FitTogether(l, r)) continue;
                    float score = left + (r < 0 ? OneHandPenalty : Score(r, Limb.RightHand, magnet)) + (l == r ? SharedPenalty : 0f);
                    if (score >= best) continue;
                    best = score;
                    targets[0] = l;
                    targets[1] = r;
                }
            }
            bool shared = targets[0] >= 0 && targets[0] == targets[1];
            leap.AimAt(PointOf(Limb.LeftHand, shared), PointOf(Limb.RightHand, shared));
        }

        Vector3? PointOf(Limb hand, bool shared)
        {
            int hold = targets[(int)hand];
            return hold < 0 ? (Vector3?)null : body.PointOn(hand, hold, shared ? 1f : 0f);
        }

        bool IsNear(int hold, Limb hand, float magnet)
        {
            HoldData data = body.Holds[hold];
            if (!data.IsFor(hand) || data.Position.y < origin.y - LowestTarget || (data.Position - Aim).sqrMagnitude > Mathf.Pow(magnet + HandAside, 2f)) return false;
            foreach (LimbData limb in body.Limbs)
                if (limb.Hold == hold) return false;
            return true;
        }

        float Score(int hold, Limb hand, float magnet)
        {
            HoldData data = body.Holds[hold];
            Vector3 aside = data.Position - Aim - new Vector3(hand.Side() * HandAside, 0f, 0f);
            // The arm will come from below.
            float grip = GripQuality.Evaluate(data.DirectionFor(hand), data.Friction, new Vector3(0f, 0.57f, -FromTheWall));
            return aside.magnitude / magnet - 0.3f * grip;
        }

        /// <summary>One body can hang on both of them, and the arms are not crossed.</summary>
        bool FitTogether(int left, int right)
        {
            if (left == right) return body.Holds[left].TwoHands;
            Vector3 between = body.Holds[right].Position - body.Holds[left].Position;
            return between.x > 0f && between.x < 1.1f && Mathf.Abs(between.y) < 0.5f;
        }

        void PushOff()
        {
            // What the player saw is what happens. With a red target the jump falls short, but it is a jump.
            Leap.Outcome outcome = leap.Commit(body.Hips, body.Velocity);
            Spare = outcome.Spare;
            if (Leap.IsHopeless(outcome)) return;       // too weak even to leave the holds: the body stands up again
            debt = body.Tuning.fatigue ? leap.Price(outcome.Height) : 0f;
            progress = leap.Start;
            Phase = JumpPhase.Push;
            Count++;
        }

        /// <summary>One step of the push, the flight or the catch, instead of LimbControl, HipPlanner and the usual BodyMotion.</summary>
        public void Move(float dt)
        {
            Pay(dt);
            Vector3 acceleration = -body.Up * BodyMotion.Gravity;
            if (Phase == JumpPhase.Push)
            {
                acceleration = leap.Acceleration(ref progress, body.Hips, body.Velocity);
                foreach (LimbData limb in body.Limbs)
                    if (limb.State == LimbState.Planted && (progress.Holding & 1 << (int)limb.Id) == 0) Leave(limb);
                if (progress.Stage == Leap.Stage.Flight) Phase = JumpPhase.Flight;
            }
            motion.Carry(acceleration, dt);
            if (Phase == JumpPhase.Catch) limbs.Move(Vector2.zero, dt);
            else limbs.Fly(dt, Phase == JumpPhase.Flight);
            if (Phase == JumpPhase.Flight && body.PlantedMask != 0) Phase = JumpPhase.Catch;
            if (Phase == JumpPhase.Flight && IsMissed()) falls.Miss(Mathf.Max(targets[0], targets[1]));
            motion.BuildPose(dt);
            if (Phase == JumpPhase.Flight) balance.InTheAir();
            else balance.Solve(motion.Push, true);
            balance.Spend(dt);
            falls.Step();
            if (falls.Phase != ClimberPhase.Holding) Phase = JumpPhase.None;
            if (Phase != JumpPhase.Catch || Vector3.Dot(body.Velocity, body.Up) > 0f) return;
            Phase = JumpPhase.None;
            planner.StartFrom(body.Hips);
        }

        void Leave(LimbData limb)
        {
            int target = limb.Id.IsHand() ? targets[(int)limb.Id] : -1;
            if (target >= 0) limbs.SendTo(limb, target, targets[0] == targets[1]);
            else limbs.LetGo(limb);
        }

        /// <summary>On the way down and too low for every hand.</summary>
        bool IsMissed()
        {
            if (Vector3.Dot(body.Velocity, body.Up) >= 0f) return false;
            for (int i = 0; i < 2; i++)
            {
                LimbData hand = body.Limbs[i];
                if (hand.State == LimbState.Placing && (body.Target(hand) - body.Hips - body.Root(hand)).magnitude <= hand.Reach) return false;
            }
            return true;
        }

        void Pay(float dt)
        {
            float now = Mathf.Min(debt, PaySpeed * dt);
            debt -= now;
            for (int i = 0; i < 2; i++) body.Limbs[i].Energy = Mathf.Max(0f, body.Limbs[i].Energy - now);
        }
    }
}
