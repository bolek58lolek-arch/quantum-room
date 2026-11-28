using System;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace QuantumRoom.Quantum
{
    /// <summary>
    /// Zapis stanu w notacji Diraca do wyświetlania na terminalu,
    /// np. "0.707|0⟩ + 0.707|1⟩" lub "|0⟩".
    /// </summary>
    public static class DiracFormatter
    {
        private const double Epsilon = 1e-9;

        public static string Format(StateVector state, int decimals = 3)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));

            var sb = new StringBuilder();
            for (int i = 0; i < state.Dimension; i++)
            {
                Complex a = state.GetAmplitude(i);
                if (a.Magnitude < Epsilon) continue;

                string ket = "|" + state.BasisLabel(i) + "⟩";
                bool isFirst = sb.Length == 0;

                if (IsReal(a))
                {
                    double re = a.Real;
                    string sign = re < 0 ? (isFirst ? "-" : " - ") : (isFirst ? "" : " + ");
                    double abs = Math.Abs(re);
                    string coef = Math.Abs(abs - 1) < Epsilon ? "" : Number(abs, decimals);
                    sb.Append(sign).Append(coef).Append(ket);
                }
                else
                {
                    if (!isFirst) sb.Append(" + ");
                    sb.Append('(').Append(ComplexNumber(a, decimals)).Append(')').Append(ket);
                }
            }
            return sb.Length == 0 ? "0" : sb.ToString();
        }

        /// <summary>
        /// Krótka nazwa znanego stanu jednego kubitu: |0⟩, |1⟩, |+⟩, |−⟩, |i⟩, |−i⟩.
        /// Faza globalna jest pomijana (−|1⟩ to fizycznie ten sam stan co |1⟩).
        /// Zwraca null, gdy stan nie jest jednym z nich albo układ ma więcej kubitów.
        /// </summary>
        public static string ShortName(StateVector state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.QubitCount == 2) return TwoQubitName(state);
            if (state.QubitCount != 1) return null;

            Complex a = state.GetAmplitude(0);
            Complex b = state.GetAmplitude(1);

            // Usuń fazę globalną: pierwsza niezerowa amplituda ma być rzeczywista i dodatnia.
            Complex reference = a.Magnitude > 1e-6 ? a : b;
            Complex unphase = Complex.Conjugate(reference) / reference.Magnitude;
            a *= unphase;
            b *= unphase;

            const double tol = 1e-6;
            double h = 1.0 / Math.Sqrt(2.0);
            if (Near(a, 1, 0, tol) && Near(b, 0, 0, tol)) return "|0⟩";
            if (Near(a, 0, 0, tol) && Near(b, 1, 0, tol)) return "|1⟩";
            if (Near(a, h, 0, tol) && Near(b, h, 0, tol)) return "|+⟩";
            if (Near(a, h, 0, tol) && Near(b, -h, 0, tol)) return "|−⟩";
            if (Near(a, h, 0, tol) && Near(b, 0, h, tol)) return "|i⟩";
            if (Near(a, h, 0, tol) && Near(b, 0, -h, tol)) return "|−i⟩";
            return null;
        }

        /// <summary>
        /// Dwa kubity: stany bazowe (|00⟩…|11⟩) i cztery stany Bella:
        /// |Φ+⟩ = (|00⟩+|11⟩)/√2, |Φ−⟩ = (|00⟩−|11⟩)/√2, |Ψ+⟩ = (|01⟩+|10⟩)/√2, |Ψ−⟩ = (|01⟩−|10⟩)/√2.
        /// </summary>
        private static string TwoQubitName(StateVector state)
        {
            var a = new Complex[4];
            for (int i = 0; i < 4; i++) a[i] = state.GetAmplitude(i);

            int first = 0;
            while (first < 4 && a[first].Magnitude < 1e-6) first++;
            if (first == 4) return null;
            Complex unphase = Complex.Conjugate(a[first]) / a[first].Magnitude;
            for (int i = 0; i < 4; i++) a[i] *= unphase;

            const double tol = 1e-6;
            double h = 1.0 / Math.Sqrt(2.0);

            for (int i = 0; i < 4; i++)
            {
                bool basis = true;
                for (int j = 0; j < 4; j++)
                    basis &= Near(a[j], i == j ? 1 : 0, 0, tol);
                if (basis) return "|" + state.BasisLabel(i) + "⟩";
            }

            bool zero1 = Near(a[1], 0, 0, tol) && Near(a[2], 0, 0, tol);
            bool zero0 = Near(a[0], 0, 0, tol) && Near(a[3], 0, 0, tol);
            if (zero1 && Near(a[0], h, 0, tol) && Near(a[3], h, 0, tol)) return "|Φ+⟩";
            if (zero1 && Near(a[0], h, 0, tol) && Near(a[3], -h, 0, tol)) return "|Φ−⟩";
            if (zero0 && Near(a[1], h, 0, tol) && Near(a[2], h, 0, tol)) return "|Ψ+⟩";
            if (zero0 && Near(a[1], h, 0, tol) && Near(a[2], -h, 0, tol)) return "|Ψ−⟩";
            return null;
        }

        private static bool Near(Complex c, double re, double im, double tol) =>
            Math.Abs(c.Real - re) < tol && Math.Abs(c.Imaginary - im) < tol;

        private static bool IsReal(Complex c) => Math.Abs(c.Imaginary) < Epsilon;

        private static string Number(double value, int decimals) =>
            value.ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture);

        private static string ComplexNumber(Complex c, int decimals)
        {
            string re = Number(c.Real, decimals);
            string im = Number(Math.Abs(c.Imaginary), decimals);
            return Math.Abs(c.Real) < Epsilon
                ? (c.Imaginary < 0 ? "-" : "") + im + "i"
                : re + (c.Imaginary < 0 ? " - " : " + ") + im + "i";
        }
    }
}
