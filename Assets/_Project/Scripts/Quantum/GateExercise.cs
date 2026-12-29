using System;

namespace QuantumRoom.Quantum
{
    /// <summary>
    /// Zadanie rachunkowe „macierz bramki × kolumna amplitud” dla rzeczywistych amplitud jednego kubitu.
    /// Poprawny wynik liczony jest z macierzy bramki, a nie wpisany na sztywno.
    /// </summary>
    public sealed class GateExercise
    {
        private const double Tolerance = 1e-6;

        public Gate Gate { get; }
        /// <summary>Amplituda przy |0⟩ (górna liczba kolumny).</summary>
        public double Alpha { get; }
        /// <summary>Amplituda przy |1⟩ (dolna liczba kolumny).</summary>
        public double Beta { get; }

        public GateExercise(Gate gate, double alpha, double beta)
        {
            Gate = gate ?? throw new ArgumentNullException(nameof(gate));
            // Dane z Inspektora są typu float, stąd luźniejsza tolerancja normalizacji.
            if (Math.Abs(alpha * alpha + beta * beta - 1) > 1e-4)
                throw new ArgumentException("Stan musi być znormalizowany: α² + β² = 1.");
            Alpha = alpha;
            Beta = beta;
        }

        /// <summary>Element macierzy (część rzeczywista) w wierszu i kolumnie 0/1.</summary>
        public double Element(int row, int column)
        {
            if (row < 0 || row > 1) throw new ArgumentOutOfRangeException(nameof(row));
            if (column < 0 || column > 1) throw new ArgumentOutOfRangeException(nameof(column));
            return row == 0
                ? (column == 0 ? Gate.M00 : Gate.M01).Real
                : (column == 0 ? Gate.M10 : Gate.M11).Real;
        }

        /// <summary>Wiersz macierzy × kolumna stanu: 0 = nowa amplituda |0⟩, 1 = nowa amplituda |1⟩.</summary>
        public double Expected(int row) => Element(row, 0) * Alpha + Element(row, 1) * Beta;

        public bool IsCorrect(int row, double answer) => Math.Abs(Expected(row) - answer) < Tolerance;
    }
}
