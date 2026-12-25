using System;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>One limb on one hold. Forces are in body weights (BW).</summary>
    public struct Contact
    {
        public Vector3 Position;
        public Vector3 Direction;   // direction in which the hold pushes back
        public float Friction;
        /// <summary>What the hold gives. The load is shared in proportion to it.</summary>
        public float Capacity;
        /// <summary>
        /// What the muscles give, or 0 when they do not matter. It is only a limit and does not change the sharing: legs carry the body
        /// also in a crouch, as long as they can. As a hint it would send the weight to the arms and make a crouch cheap.
        /// </summary>
        public float Muscle;

        public readonly float Limit => Muscle > 0f ? Mathf.Min(Capacity, Muscle) : Capacity;
    }

    /// <summary>
    /// Port of docs/analiza/modele/effort_solver.py (augmented Lagrangian + FISTA).
    /// min sum(|f|/cap)^2 subject to force and moment balance, friction cones and force limits.
    /// Wall space: x = right, y = up the wall, z = from the wall towards the climber.
    /// Allocation free after construction. Change the formula in Python first.
    /// </summary>
    public sealed class EffortSolver
    {
        public const int MaxContacts = 4;
        const double K = 50.0;
        // Balanced bodies need less than 0.25.
        const double MaxLambda = 0.5;
        const int N = MaxContacts * 3;

        readonly double[] x = new double[N], xNext = new double[N], y = new double[N], grad = new double[N];
        readonly double[] r = new double[N], g = new double[N], weight = new double[MaxContacts];
        readonly double[] lambda = new double[6], b = new double[6], ax = new double[6], v = new double[6];

        /// <summary>Force each hold applies to the climber.</summary>
        public readonly Vector3[] Forces = new Vector3[MaxContacts];
        /// <summary>Force that is missing for balance: demand - sum of forces.</summary>
        public Vector3 ForceDeficit { get; private set; }
        /// <summary>Unbalanced moment around the centre of mass.</summary>
        public Vector3 MomentError { get; private set; }

        /// <param name="demand">Total force the holds must give: up + acceleration / g.</param>
        /// <param name="warmStart">Reuse the last solution. Only valid for the same set of limbs.</param>
        /// <returns>Residual: how much balance is missing.</returns>
        public float Solve(Contact[] contacts, int count, Vector3 com, Vector3 demand,
            int outer = 10, int inner = 50, bool warmStart = false)
        {
            if (count > MaxContacts) throw new ArgumentOutOfRangeException(nameof(count));
            if (warmStart) LimitLambda();
            else Reset();
            b[0] = demand.x; b[1] = demand.y; b[2] = demand.z;

            double maxWeight = 0;
            for (int i = 0; i < count; i++)
            {
                var offset = contacts[i].Position - com;
                r[3 * i] = offset.x; r[3 * i + 1] = offset.y; r[3 * i + 2] = offset.z;
                double gx = contacts[i].Direction.x, gy = contacts[i].Direction.y, gz = contacts[i].Direction.z;
                double length = Math.Sqrt(gx * gx + gy * gy + gz * gz);
                g[3 * i] = gx / length; g[3 * i + 1] = gy / length; g[3 * i + 2] = gz / length;
                double cap = Math.Max(contacts[i].Capacity, 1e-3);
                weight[i] = 1.0 / (cap * cap);
                maxWeight = Math.Max(maxWeight, weight[i]);
            }

            int n = 3 * count;
            double step = 1.0 / (maxWeight + K * LargestEigenvalue(count));

            for (int o = 0; o < outer; o++)
            {
                Array.Copy(x, y, n);
                double t = 1.0;
                for (int it = 0; it < inner; it++)
                {
                    Multiply(y, count, ax);
                    for (int j = 0; j < 6; j++) v[j] = K * (ax[j] - b[j] - lambda[j]);
                    MultiplyTransposed(v, count, grad);

                    double tNext = (1.0 + Math.Sqrt(1.0 + 4.0 * t * t)) / 2.0;
                    double momentum = (t - 1.0) / tNext;
                    for (int i = 0; i < count; i++)
                    {
                        int a = 3 * i;
                        for (int j = a; j < a + 3; j++)
                            xNext[j] = y[j] - step * (weight[i] * y[j] + grad[j]);
                        Project(a, contacts[i].Friction, contacts[i].Limit);
                        for (int j = a; j < a + 3; j++)
                        {
                            y[j] = xNext[j] + momentum * (xNext[j] - x[j]);
                            x[j] = xNext[j];
                        }
                    }
                    t = tNext;
                }
                Multiply(x, count, ax);
                for (int j = 0; j < 6; j++) lambda[j] += b[j] - ax[j];
            }

            double error = 0;
            for (int j = 0; j < 6; j++) error += (ax[j] - b[j]) * (ax[j] - b[j]);
            for (int i = 0; i < MaxContacts; i++)
                Forces[i] = i < count ? new Vector3((float)x[3 * i], (float)x[3 * i + 1], (float)x[3 * i + 2]) : Vector3.zero;
            ForceDeficit = new Vector3((float)(b[0] - ax[0]), (float)(b[1] - ax[1]), (float)(b[2] - ax[2]));
            MomentError = new Vector3((float)ax[3], (float)ax[4], (float)ax[5]);
            return (float)Math.Sqrt(error);
        }

        public void Reset()
        {
            Array.Clear(x, 0, N);
            Array.Clear(lambda, 0, 6);
        }

        /// <summary>
        /// The multipliers grow for as long as balance is missing. Without a limit a warm start would go on reporting that
        /// long after the body has found its balance again.
        /// </summary>
        void LimitLambda()
        {
            double square = 0;
            for (int j = 0; j < 6; j++) square += lambda[j] * lambda[j];
            if (square <= MaxLambda * MaxLambda) return;
            double shrink = MaxLambda / Math.Sqrt(square);
            for (int j = 0; j < 6; j++) lambda[j] *= shrink;
        }

        /// <summary>Starts this solver from another one's solution (probing poses near the current one).</summary>
        public void CopyStateFrom(EffortSolver other)
        {
            Array.Copy(other.x, x, N);
            Array.Copy(other.lambda, lambda, 6);
        }

        // Projection onto the friction cone intersected with the ball |f| <= cap.
        void Project(int a, double mu, double cap)
        {
            double fx = xNext[a], fy = xNext[a + 1], fz = xNext[a + 2];
            double gx = g[a], gy = g[a + 1], gz = g[a + 2];
            double normal = fx * gx + fy * gy + fz * gz;
            double tx = fx - normal * gx, ty = fy - normal * gy, tz = fz - normal * gz;
            double tangent = Math.Sqrt(tx * tx + ty * ty + tz * tz);
            if (tangent > mu * normal)
            {
                if (mu * tangent <= -normal)
                {
                    xNext[a] = xNext[a + 1] = xNext[a + 2] = 0;
                    return;
                }
                double n2 = (normal + mu * tangent) / (1 + mu * mu);
                double s = mu * n2 / Math.Max(tangent, 1e-9);
                fx = n2 * gx + s * tx; fy = n2 * gy + s * ty; fz = n2 * gz + s * tz;
            }
            double m = Math.Sqrt(fx * fx + fy * fy + fz * fz);
            double scale = m <= cap ? 1.0 : cap / m;
            xNext[a] = fx * scale; xNext[a + 1] = fy * scale; xNext[a + 2] = fz * scale;
        }

        // [sum f, sum r x f]
        void Multiply(double[] f, int count, double[] result)
        {
            double f0 = 0, f1 = 0, f2 = 0, m0 = 0, m1 = 0, m2 = 0;
            for (int a = 0; a < 3 * count; a += 3)
            {
                double fx = f[a], fy = f[a + 1], fz = f[a + 2], rx = r[a], ry = r[a + 1], rz = r[a + 2];
                f0 += fx; f1 += fy; f2 += fz;
                m0 += ry * fz - rz * fy; m1 += rz * fx - rx * fz; m2 += rx * fy - ry * fx;
            }
            result[0] = f0; result[1] = f1; result[2] = f2; result[3] = m0; result[4] = m1; result[5] = m2;
        }

        void MultiplyTransposed(double[] w, int count, double[] result)
        {
            for (int a = 0; a < 3 * count; a += 3)
            {
                double rx = r[a], ry = r[a + 1], rz = r[a + 2];
                result[a] = w[0] + w[4] * rz - w[5] * ry;
                result[a + 1] = w[1] + w[5] * rx - w[3] * rz;
                result[a + 2] = w[2] + w[3] * ry - w[4] * rx;
            }
        }

        double LargestEigenvalue(int count)
        {
            for (int j = 0; j < 6; j++) v[j] = 1.0 + 0.1 * j;
            double value = 1;
            for (int it = 0; it < 10; it++)
            {
                double norm = 0;
                for (int j = 0; j < 6; j++) norm += v[j] * v[j];
                norm = Math.Sqrt(norm);
                for (int j = 0; j < 6; j++) v[j] /= norm;
                MultiplyTransposed(v, count, grad);
                Multiply(grad, count, v);
                value = 0;
                for (int j = 0; j < 6; j++) value += v[j] * v[j];
                value = Math.Sqrt(value);
            }
            return value * 1.05;
        }
    }
}
