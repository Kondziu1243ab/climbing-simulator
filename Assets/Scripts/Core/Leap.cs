using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>
    /// The physics of a jump: how hard the body can push itself off its holds and where it flies. Port of docs/analiza/modele/jump_model.py.
    /// The push is limited by the muscles, which get weaker the faster the body goes, and by the holds, which have to give all of it.
    /// The feet leave first, when the legs are straight. Then the arms pull for a moment alone, and the rest is a stone in the air.
    /// The same formulas move the body and tell the player before the jump whether it is long enough, so the colour of the target cannot lie.
    /// </summary>
    sealed class Leap
    {
        /// <summary>Brake: the button was let go on the way down, and the body has to stop first.</summary>
        public enum Stage { Brake, Push, Pull, Flight }

        /// <summary>How far a jump has got: its stage and the limbs that still hold (one bit for each).</summary>
        public struct Progress
        {
            public Stage Stage;
            public int Holding;
            /// <summary>Time since the release of the button (s).</summary>
            public float Seconds;
        }

        /// <summary>What the player knows about a jump before it.</summary>
        public struct Outcome
        {
            /// <summary>How much higher than necessary the hands get, in metres. Below zero they do not reach the holds.</summary>
            public float Spare;
            /// <summary>At the best moment of the flight: how high the body is above the start, and how far beside the holds.</summary>
            public float Height, Beside;
        }

        /// <summary>The highest force of all limbs together (BW) and the part of the legs in it. Measured: Hugues et al. 2025.</summary>
        const float Peak = 2.26f, Legs = 0.65f;
        /// <summary>A limb this straight does not push or pull any more, and nobody pushes longer than this way (m).</summary>
        const float Straight = 0.98f, LongestPush = 0.6f;
        /// <summary>A body that has not left the wall by now is climbing and not jumping (s).</summary>
        const float LongestTime = 0.9f;
        /// <summary>The hands let go when the shoulders are this far above them (m).</summary>
        const float ShouldersOver = 0.2f;
        /// <summary>Balance (BW) that a push may cost. Half of the tolerance, so a jump on its own uses up no grace.</summary>
        const float Allowed = 0.04f;
        /// <summary>A body that never gets faster than this (m/s) only stands up.</summary>
        const float Standing = 0.3f;
        /// <summary>Places on the way of the push where the holds are measured.</summary>
        const int Samples = 5, Pulls = 4;
        /// <summary>Everything that Measure has to look at.</summary>
        public const int Places = Samples + Pulls;
        const float Dt = 0.01f, FarAway = -9f;
        const int Hands = 0b0011, Feet = 0b1100;

        readonly ClimberBody body;
        readonly EffortSolver solver = new EffortSolver();
        readonly Contact[] contacts = new Contact[4];
        readonly float[] limits = new float[Samples];
        /// <summary>Part of its strength that each limb has in its muscles now, and in its grip once the jump is paid.</summary>
        readonly float[] strength = new float[4], paid = new float[4];
        readonly Vector3[] targets = new Vector3[2];
        readonly bool[] wanted = new bool[2];
        Vector3 start, way = Vector3.up;
        float angle, length, enough;
        /// <summary>How hard the body can stop on the way down (g).</summary>
        float brake;
        /// <summary>What the hands alone can carry, from the place where the feet leave to the one where the hands let go.</summary>
        readonly float[] alone = new float[Pulls];

        public Leap(ClimberBody body) => this.body = body;

        /// <summary>Where the push begins. Forgets the jump before.</summary>
        /// <param name="tired">Energy that the hands will have paid by the end of the push.</param>
        public void Begin(Vector3 from, float tired)
        {
            start = from;
            angle = 0f;
            foreach (LimbData limb in body.Limbs)
            {
                strength[(int)limb.Id] = limb.State != LimbState.Planted ? 0f : Fatigue.Strength(limb.Energy, body.Tuning);
                paid[(int)limb.Id] = Fatigue.Strength(Mathf.Max(0f, limb.Energy - (limb.Id.IsHand() ? tired : 0f)), body.Tuning);
            }
            Turn(0f);
            for (int i = 0; i < Places; i++) Measure(i);
            brake = Mathf.Max(0.1f, limits[0]);
        }

        /// <summary>The holds to reach. Null for a hand without one.</summary>
        public void AimAt(Vector3? left, Vector3? right)
        {
            wanted[0] = left.HasValue;
            wanted[1] = right.HasValue;
            targets[0] = left ?? default;
            targets[1] = right ?? default;
        }

        /// <summary>Looks how far the hardest jump from here goes, and turns the push so that it ends below the holds.</summary>
        public Outcome Look(Vector3 hips, Vector3 velocity, int rounds)
        {
            Outcome best = default;
            for (int i = 0; i < rounds; i++)
            {
                best = Try(hips, velocity);
                if (i < rounds - 1) Correct(best);
            }
            return best;
        }

        /// <summary>The last look before the jump, with the holds measured once more for the final angle.</summary>
        public Outcome Commit(Vector3 hips, Vector3 velocity)
        {
            Look(hips, velocity, 4);
            for (int i = 0; i < Places; i++) Measure(i);
            return Look(hips, velocity, 4);
        }

        /// <summary>The body does not even get off its holds.</summary>
        public static bool IsHopeless(in Outcome outcome) => outcome.Spare <= FarAway;

        public Progress Start => new Progress { Stage = Stage.Brake, Holding = body.PlantedMask };

        void Correct(in Outcome last)
        {
            if (last.Spare > FarAway) Turn(Mathf.Clamp(angle + last.Beside / Mathf.Max(0.5f, last.Height), -1.2f, 1.2f));
        }

        void Turn(float to)
        {
            angle = to;
            way = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
            length = 0f;
            for (int i = 2; i < 4; i++)
            {
                if (body.Limbs[i].State != LimbState.Planted) continue;
                Vector3 from = start + BodyModel.Root((Limb)i) - body.Limbs[i].Tip;
                float along = Vector3.Dot(from, way), reach = Straight * BodyModel.LegReach, inside = along * along - from.sqrMagnitude + reach * reach;
                if (inside > 0f) length = Mathf.Max(length, Mathf.Sqrt(inside) - along);
            }
            length = Mathf.Clamp((LetGoHeight - start.y) / way.y, 0f, Mathf.Min(length, LongestPush));
        }

        /// <summary>What the holds allow in one place of the push or of the pull after it. It costs six solutions, so during the crouch one place per step is enough.</summary>
        public void Measure(int place)
        {
            int sample = Mathf.Min(place, Samples - 1);
            // At the very end no leg would touch its hold any more.
            Vector3 hips = start + way * (0.97f * length * sample / (Samples - 1));
            if (place >= Samples)
            {
                float up = Mathf.Lerp(hips.y, Mathf.Max(hips.y, LetGoHeight), (place - Samples) / (Pulls - 1f));
                alone[place - Samples] = HandsAlone(new Vector3(hips.x, up, hips.z));
                return;
            }
            int count = Gather(hips, StillHolding(body.PlantedMask, hips));
            Vector3 com = hips + body.ComOffset;
            float low = -0.5f, high = Peak - 1f;
            if (Missing(count, com, body.Up + way * high) <= Allowed) low = high;
            else
                for (int i = 0; i < 5; i++)
                {
                    float middle = (low + high) / 2f;
                    if (Missing(count, com, body.Up + way * middle) <= Allowed) low = middle;
                    else high = middle;
                }
            limits[sample] = low;
        }

        float HandsAlone(Vector3 hips)
        {
            int count = Gather(hips, StillHolding(body.PlantedMask & Hands, hips));
            float low = 0f, high = 1f;
            for (int i = 0; i < 5; i++)
            {
                float middle = (low + high) / 2f;
                if (Missing(count, hips + body.ComOffset, body.Up * middle) <= Allowed) low = middle;
                else high = middle;
            }
            return low;
        }

        /// <summary>Height of the hips at which the hands let go.</summary>
        float LetGoHeight => (body.Limbs[0].Tip.y + body.Limbs[1].Tip.y) / 2f + ShouldersOver - BodyModel.Torso;

        float Missing(int count, Vector3 com, Vector3 demand) => solver.Solve(contacts, count, com, demand);

        int Gather(Vector3 hips, int holding)
        {
            int count = 0;
            bool feet = (holding & Feet) != 0;
            foreach (LimbData limb in body.Limbs)
            {
                if ((holding & 1 << (int)limb.Id) != 0)
                {
                    // The muscles have their own limit in the jump: it falls with the speed of the body.
                    contacts[count] = body.GripOf(limb, limb.Hold, hips + BodyModel.Root(limb.Id));
                    contacts[count++].Capacity *= limb.Grip * paid[(int)limb.Id];
                }
                // A foot that has just left its hold still leans against the wall.
                else if (!feet && !limb.Id.IsHand() && limb.State == LimbState.Planted) contacts[count++] = ClimberBody.WallAt(limb.Tip);
            }
            return count;
        }

        /// <summary>Without the limbs that are straight and that the body moves away from. In a jump aside the hand at the back lets go first.</summary>
        int StillHolding(int holding, Vector3 hips)
        {
            foreach (LimbData limb in body.Limbs)
            {
                Vector3 bone = hips + BodyModel.Root(limb.Id) - limb.Tip;
                if (bone.sqrMagnitude > Sqr(Straight * BodyModel.Reach(limb.Id)) && Vector3.Dot(bone, way) > 0f) holding &= ~(1 << (int)limb.Id);
            }
            return holding;
        }

        /// <summary>Strength of a pair of limbs, 1 when both hold and are rested.</summary>
        float Pair(int holding, int first)
        {
            float sum = 0f;
            for (int i = first; i < first + 2; i++)
                if ((holding & 1 << i) != 0) sum += strength[i] / 2f;
            return sum;
        }

        static float Sqr(float x) => x * x;

        /// <summary>Acceleration of the body in this moment (m/s²), gravity included. Moves on to the next stage when it is time.</summary>
        public Vector3 Acceleration(ref Progress now, Vector3 hips, Vector3 velocity)
        {
            const float gravity = BodyMotion.Gravity;
            Vector3 fall = -body.Up * gravity;
            float speed = Vector3.Dot(velocity, way), top = body.Tuning.jumpSpeed;
            float rise = Vector3.Dot(velocity, body.Up);
            now.Seconds += Dt;
            if (now.Stage == Stage.Brake)
            {
                if (velocity.sqrMagnitude > 1e-6f) return Vector3.ClampMagnitude(-velocity / Dt, brake * gravity);
                now.Stage = Stage.Push;
            }
            // A limb that would be straight after this step must not jerk the body.
            now.Holding = StillHolding(now.Holding, hips + velocity * Dt);
            // Fast enough to get there without any more help, or too high to pull.
            if (now.Seconds > LongestTime || rise > 0f && (hips.y >= LetGoHeight || hips.y + rise * rise / (2f * gravity) >= enough)) now.Stage = Stage.Flight;
            if (now.Stage == Stage.Push)
            {
                float along = Vector3.Dot(hips - start, way);
                if ((now.Holding & Feet) == 0 || along >= LongestPush) now.Stage = Stage.Pull;
                else
                {
                    float force = Peak * (Legs * Pair(now.Holding, 2) + (1f - Legs) * Pair(now.Holding, 0)) * (1f - Mathf.Max(0f, speed) / top);
                    float up = Vector3.Dot(way, body.Up), muscles = Mathf.Sqrt(Mathf.Max(0f, up * up - 1f + force * force)) - up;
                    return way * (Mathf.Min(muscles, LimitAt(along)) * gravity);
                }
            }
            if (now.Stage == Stage.Pull)
            {
                now.Holding &= Hands;
                float straight = start.y + way.y * length;
                if (rise <= 0f || now.Holding == 0) now.Stage = Stage.Flight;
                else return fall * (1f - Mathf.Min(Between(alone, Mathf.InverseLerp(straight, LetGoHeight, hips.y)), Peak * (1f - Legs) * Pair(now.Holding, 0) * (1f - rise / top)));
            }
            now.Holding = 0;
            return fall;
        }

        float LimitAt(float along) => Between(limits, length > 0f ? Mathf.Clamp01(along / (0.97f * length)) : 0f);

        static float Between(float[] samples, float part)
        {
            float at = part * (samples.Length - 1);
            int below = Mathf.Min((int)at, samples.Length - 2);
            return Mathf.Lerp(samples[below], samples[below + 1], at - below);
        }

        /// <summary>The whole jump step by step, exactly as the body will do it.</summary>
        Outcome Try(Vector3 hips, Vector3 velocity)
        {
            var best = new Outcome { Spare = FarAway };
            float from = hips.y, fastest = 0f;
            bool flies = false;
            enough = Height(hips) + body.Tuning.jumpSpare;
            Progress now = Start;
            for (int i = 0; i < 200; i++)
            {
                velocity += Acceleration(ref now, hips, velocity) * Dt;
                Vector3 free = hips + velocity * Dt;
                hips = body.ClampToReach(free, now.Holding);
                velocity += (hips - free) / Dt;
                fastest = Mathf.Max(fastest, velocity.y);
                bool falls = velocity.y <= 0f;
                if (now.Stage != Stage.Flight) continue;
                if (!flies && (now.Seconds > LongestTime || fastest < Standing)) break;
                flies = true;
                float spare = Spare(hips);
                if (spare > best.Spare) best = new Outcome { Spare = spare, Height = hips.y - from, Beside = Middle() - hips.x };
                else if (falls) break;
            }
            return best;
        }

        /// <summary>How much higher than necessary the body is for both hands. Far beside the holds it is far too low.</summary>
        public float Spare(Vector3 hips)
        {
            float least = float.PositiveInfinity;
            for (int i = 0; i < 2; i++)
                if (wanted[i]) least = Mathf.Min(least, hips.y - Needed(i, hips));
            return least;
        }

        float Height(Vector3 hips)
        {
            float highest = float.NegativeInfinity;
            for (int i = 0; i < 2; i++)
                if (wanted[i]) highest = Mathf.Max(highest, Needed(i, new Vector3(Middle(), hips.y, hips.z)));
            return highest;
        }

        /// <summary>Height of the hips from which this hand just reaches its hold.</summary>
        float Needed(int hand, Vector3 hips)
        {
            Vector3 root = BodyModel.Root((Limb)hand), to = targets[hand] - hips - root;
            float square = Sqr(BodyModel.ArmReach - 2f * ClimberBody.ReachMargin) - to.x * to.x - to.z * to.z;
            // Out of reach on the side: as if the arm were bent downwards by what is missing.
            return targets[hand].y - root.y - (square > 0f ? Mathf.Sqrt(square) : square * 2f);
        }

        /// <summary>Where the hips belong below the holds.</summary>
        float Middle()
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < 2; i++)
                if (wanted[i])
                {
                    sum += targets[i].x - BodyModel.Root((Limb)i).x;
                    count++;
                }
            return sum / count;
        }

        /// <summary>The energy that both hands pay for this jump: the higher, the more.</summary>
        public float Price(float height) => body.Tuning.jumpCost * Mathf.Clamp(height / FullHeight, 0.25f, 1.25f);

        /// <summary>From the crouch to the highest point of a jump of one metre (m).</summary>
        const float FullHeight = 1.1f;
    }
}
