using System;
using System.Numerics;

namespace QuantumRoom.Quantum
{
    /// <summary>
    /// Jednokubitowa bramka kwantowa – unitarna macierz 2×2.
    /// Działa na wektor (α, β) stanu α|0⟩ + β|1⟩:
    /// [α', β'] = [[m00, m01], [m10, m11]] · [α, β].
    /// </summary>
    public sealed class Gate
    {
        private const double UnitaryTolerance = 1e-9;

        public string Name { get; }
        public Complex M00 { get; }
        public Complex M01 { get; }
        public Complex M10 { get; }
        public Complex M11 { get; }

        public Gate(string name, Complex m00, Complex m01, Complex m10, Complex m11)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("Bramka musi mieć nazwę.", nameof(name));

            Name = name;
            M00 = m00; M01 = m01; M10 = m10; M11 = m11;

            if (!IsUnitary())
                throw new ArgumentException($"Macierz bramki {name} nie jest unitarna.");
        }

        /// <summary>Sprawdza U†U = I (z tolerancją numeryczną).</summary>
        public bool IsUnitary()
        {
            // Kolumny muszą być znormalizowane i ortogonalne.
            double col0 = M00.Magnitude * M00.Magnitude + M10.Magnitude * M10.Magnitude;
            double col1 = M01.Magnitude * M01.Magnitude + M11.Magnitude * M11.Magnitude;
            Complex dot = Complex.Conjugate(M00) * M01 + Complex.Conjugate(M10) * M11;

            return Math.Abs(col0 - 1) < UnitaryTolerance
                && Math.Abs(col1 - 1) < UnitaryTolerance
                && dot.Magnitude < UnitaryTolerance;
        }

        public override string ToString() => Name;
    }

    /// <summary>Standardowe bramki jednokubitowe.</summary>
    public static class Gates
    {
        private static readonly double InvSqrt2 = 1.0 / Math.Sqrt(2.0);

        /// <summary>Identyczność – nic nie zmienia.</summary>
        public static readonly Gate I = new Gate("I", 1, 0, 0, 1);

        /// <summary>Pauli-X (kwantowe NOT): |0⟩ ↔ |1⟩.</summary>
        public static readonly Gate X = new Gate("X", 0, 1, 1, 0);

        /// <summary>Pauli-Z: zmienia fazę |1⟩ na −|1⟩.</summary>
        public static readonly Gate Z = new Gate("Z", 1, 0, 0, -1);

        /// <summary>Hadamard: |0⟩ → |+⟩, |1⟩ → |−⟩.</summary>
        public static readonly Gate H = new Gate("H", InvSqrt2, InvSqrt2, InvSqrt2, -InvSqrt2);

        /// <summary>
        /// Obrót o 60° wokół osi Y sfery Blocha – Ry(π/3). Z |0⟩ daje P(1) = sin²(30°) = 25%;
        /// dwa obroty: 75%, trzy: 100% (jak X).
        /// </summary>
        public static readonly Gate R = Ry("R", Math.PI / 3.0);

        /// <summary>Obrót Ry(θ) = [[cos θ/2, −sin θ/2], [sin θ/2, cos θ/2]].</summary>
        public static Gate Ry(string name, double theta)
        {
            double c = Math.Cos(theta / 2.0), s = Math.Sin(theta / 2.0);
            return new Gate(name, c, -s, s, c);
        }
    }
}
