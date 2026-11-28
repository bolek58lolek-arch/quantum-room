using System;

namespace QuantumRoom.Quantum
{
    /// <summary>
    /// Statystyka serii pomiarów: liczba jedynek w n niezależnych pomiarach ma rozkład dwumianowy B(n, p).
    /// </summary>
    public static class Statistics
    {
        private const double Epsilon = 1e-9;

        /// <summary>
        /// Zakres akceptowanych liczb jedynek dla docelowego udziału <paramref name="targetFraction"/> ± <paramref name="tolerance"/>.
        /// Np. n = 60, 75% ± 10% → 39…51.
        /// </summary>
        public static (int min, int max) AcceptedCountRange(int shots, double targetFraction, double tolerance)
        {
            if (shots < 1) throw new ArgumentOutOfRangeException(nameof(shots));
            int min = (int)Math.Ceiling((targetFraction - tolerance) * shots - Epsilon);
            int max = (int)Math.Floor((targetFraction + tolerance) * shots + Epsilon);
            return (Math.Max(0, min), Math.Min(shots, max));
        }

        /// <summary>P(min ≤ K ≤ max) dla K ~ B(n, p) – szansa, że seria trafi w zakres.</summary>
        public static double BinomialProbabilityInRange(int shots, double p, int min, int max)
        {
            if (shots < 0) throw new ArgumentOutOfRangeException(nameof(shots));
            if (p < 0 || p > 1) throw new ArgumentOutOfRangeException(nameof(p));
            min = Math.Max(0, min);
            max = Math.Min(shots, max);
            if (min > max) return 0;

            if (p <= Epsilon) return min == 0 ? 1 : 0;
            if (p >= 1 - Epsilon) return max == shots ? 1 : 0;

            // pmf liczone w logarytmach – stabilne także dla dużych n.
            double logP = Math.Log(p), logQ = Math.Log(1 - p);
            double sum = 0;
            for (int k = min; k <= max; k++)
                sum += Math.Exp(LogChoose(shots, k) + k * logP + (shots - k) * logQ);
            return Math.Min(1.0, sum);
        }

        private static double LogChoose(int n, int k)
        {
            double r = 0;
            for (int i = 1; i <= k; i++) r += Math.Log(n - k + i) - Math.Log(i);
            return r;
        }
    }
}
