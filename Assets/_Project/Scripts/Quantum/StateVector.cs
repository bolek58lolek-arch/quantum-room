using System;
using System.Numerics;

namespace QuantumRoom.Quantum
{
    /// <summary>
    /// Stan układu n kubitów jako wektor 2^n amplitud zespolonych.
    ///
    /// Konwencja indeksowania (jak w Qiskit): kubit q odpowiada bitowi q indeksu bazy.
    /// Przy zapisie etykiety bazy najstarszy kubit stoi po lewej, np. dla 2 kubitów
    /// indeks 1 = |01⟩ oznacza q0 = 1, q1 = 0.
    ///
    /// Pomiar korzysta z reguły Borna (P = |amplituda|²) i kolapsuje stan –
    /// wynik nie jest „ukryty” wcześniej, wynika ze stanu w chwili pomiaru.
    /// </summary>
    public sealed class StateVector
    {
        public const int MaxQubits = 10;
        private const double NormTolerance = 1e-9;

        private readonly Complex[] _amplitudes;

        public int QubitCount { get; }
        public int Dimension => _amplitudes.Length;

        /// <summary>Tworzy stan |0…0⟩.</summary>
        public StateVector(int qubitCount)
        {
            if (qubitCount < 1 || qubitCount > MaxQubits)
                throw new ArgumentOutOfRangeException(nameof(qubitCount), $"Obsługiwane: 1–{MaxQubits} kubitów.");

            QubitCount = qubitCount;
            _amplitudes = new Complex[1 << qubitCount];
            _amplitudes[0] = Complex.One;
        }

        private StateVector(int qubitCount, Complex[] amplitudes)
        {
            QubitCount = qubitCount;
            _amplitudes = amplitudes;
        }

        /// <summary>Tworzy stan z podanych amplitud (muszą być znormalizowane).</summary>
        public static StateVector FromAmplitudes(params Complex[] amplitudes)
        {
            if (amplitudes == null || amplitudes.Length < 2 || (amplitudes.Length & (amplitudes.Length - 1)) != 0)
                throw new ArgumentException("Liczba amplitud musi być potęgą dwójki (≥ 2).", nameof(amplitudes));

            int qubits = 0;
            while ((1 << qubits) < amplitudes.Length) qubits++;
            if (qubits > MaxQubits)
                throw new ArgumentException($"Obsługiwane: maksymalnie {MaxQubits} kubitów.", nameof(amplitudes));

            var state = new StateVector(qubits, (Complex[])amplitudes.Clone());
            if (Math.Abs(state.TotalProbability() - 1) > NormTolerance)
                throw new ArgumentException("Stan nie jest znormalizowany (suma |amplituda|² ≠ 1).", nameof(amplitudes));
            return state;
        }

        public Complex GetAmplitude(int basisIndex)
        {
            CheckBasisIndex(basisIndex);
            return _amplitudes[basisIndex];
        }

        /// <summary>Prawdopodobieństwo otrzymania stanu bazowego przy pomiarze wszystkich kubitów.</summary>
        public double Probability(int basisIndex)
        {
            CheckBasisIndex(basisIndex);
            return MagnitudeSquared(_amplitudes[basisIndex]);
        }

        /// <summary>Prawdopodobieństwa wszystkich stanów bazowych.</summary>
        public double[] Probabilities()
        {
            var result = new double[_amplitudes.Length];
            for (int i = 0; i < result.Length; i++) result[i] = MagnitudeSquared(_amplitudes[i]);
            return result;
        }

        /// <summary>Prawdopodobieństwo, że pomiar kubitu <paramref name="qubit"/> da 1.</summary>
        public double ProbabilityOfOne(int qubit)
        {
            CheckQubit(qubit);
            int mask = 1 << qubit;
            double p = 0;
            for (int i = 0; i < _amplitudes.Length; i++)
                if ((i & mask) != 0) p += MagnitudeSquared(_amplitudes[i]);
            return p;
        }

        public double TotalProbability()
        {
            double sum = 0;
            for (int i = 0; i < _amplitudes.Length; i++) sum += MagnitudeSquared(_amplitudes[i]);
            return sum;
        }

        /// <summary>Stosuje bramkę jednokubitową do kubitu <paramref name="qubit"/>.</summary>
        public void Apply(Gate gate, int qubit)
        {
            if (gate == null) throw new ArgumentNullException(nameof(gate));
            CheckQubit(qubit);

            int mask = 1 << qubit;
            for (int i = 0; i < _amplitudes.Length; i++)
            {
                if ((i & mask) != 0) continue;

                int j = i | mask;
                Complex a0 = _amplitudes[i];
                Complex a1 = _amplitudes[j];
                _amplitudes[i] = gate.M00 * a0 + gate.M01 * a1;
                _amplitudes[j] = gate.M10 * a0 + gate.M11 * a1;
            }
        }

        /// <summary>
        /// Bramka kontrolowana: stosuje <paramref name="gate"/> do <paramref name="target"/> tylko w składowych,
        /// w których <paramref name="control"/> = 1. Dla X to CNOT (CX) – podstawowa bramka splątująca.
        /// </summary>
        public void ApplyControlled(Gate gate, int control, int target)
        {
            if (gate == null) throw new ArgumentNullException(nameof(gate));
            CheckQubit(control);
            CheckQubit(target);
            if (control == target) throw new ArgumentException("Kubit kontrolny i docelowy muszą być różne.");

            int cmask = 1 << control, tmask = 1 << target;
            for (int i = 0; i < _amplitudes.Length; i++)
            {
                if ((i & cmask) == 0 || (i & tmask) != 0) continue;

                int j = i | tmask;
                Complex a0 = _amplitudes[i];
                Complex a1 = _amplitudes[j];
                _amplitudes[i] = gate.M00 * a0 + gate.M01 * a1;
                _amplitudes[j] = gate.M10 * a0 + gate.M11 * a1;
            }
        }

        /// <summary>
        /// Orakulum funkcji f: {0,1} → {0,1}: |x, y⟩ → |x, y ⊕ f(x)⟩ (x = <paramref name="input"/>, y = <paramref name="output"/>).
        /// <paramref name="table"/>: bit 0 = f(0), bit 1 = f(1). To permutacja amplitud – zawsze unitarna.
        /// </summary>
        public void ApplyOracle(int table, int input, int output)
        {
            CheckQubit(input);
            CheckQubit(output);
            if (input == output) throw new ArgumentException("Kubit wejściowy i wyjściowy orakulum muszą być różne.");
            if (table < 0 || table > 3) throw new ArgumentOutOfRangeException(nameof(table));

            int xmask = 1 << input, ymask = 1 << output;
            for (int i = 0; i < _amplitudes.Length; i++)
            {
                if ((i & ymask) != 0) continue;
                int x = (i & xmask) != 0 ? 1 : 0;
                if (((table >> x) & 1) == 0) continue;

                int j = i | ymask;
                (_amplitudes[i], _amplitudes[j]) = (_amplitudes[j], _amplitudes[i]);
            }
        }

        /// <summary>
        /// Miara splątania dwóch kubitów w stanie czystym (concurrence): C = 2·|a00·a11 − a01·a10|.
        /// 0 = stan iloczynowy (niezależne kubity), 1 = pełne splątanie (np. stany Bella).
        /// </summary>
        public double Concurrence()
        {
            if (QubitCount != 2) throw new InvalidOperationException("Concurrence jest zdefiniowane tu dla 2 kubitów.");
            return 2.0 * (_amplitudes[0] * _amplitudes[3] - _amplitudes[1] * _amplitudes[2]).Magnitude;
        }

        /// <summary>
        /// Mierzy pojedynczy kubit. Zwraca 0 lub 1 i kolapsuje stan
        /// (pozostałe kubity zachowują znormalizowaną superpozycję zgodną z wynikiem).
        /// </summary>
        public int Measure(int qubit, IRandomSource random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            CheckQubit(qubit);

            double pOne = ProbabilityOfOne(qubit);
            int result = random.NextDouble() < pOne ? 1 : 0;
            Collapse(qubit, result);
            return result;
        }

        /// <summary>
        /// Rzut stanu na wynik <paramref name="outcome"/> kubitu <paramref name="qubit"/> (z renormalizacją).
        /// Używane przez pomiar i przez dokładne liczenie gałęzi obwodu z pomiarami pośrednimi.
        /// </summary>
        public void Collapse(int qubit, int outcome)
        {
            CheckQubit(qubit);
            if (outcome != 0 && outcome != 1) throw new ArgumentOutOfRangeException(nameof(outcome));

            double pOne = ProbabilityOfOne(qubit);
            double pResult = outcome == 1 ? pOne : 1 - pOne;
            if (pResult <= 1e-15)
                throw new InvalidOperationException($"Wynik {outcome} kubitu q{qubit} ma zerowe prawdopodobieństwo.");

            int mask = 1 << qubit;
            double scale = 1.0 / Math.Sqrt(pResult);
            for (int i = 0; i < _amplitudes.Length; i++)
            {
                bool bitIsOne = (i & mask) != 0;
                _amplitudes[i] = bitIsOne == (outcome == 1) ? _amplitudes[i] * scale : Complex.Zero;
            }
        }

        /// <summary>Porównanie amplitud z tolerancją (faza globalna ma znaczenie).</summary>
        public bool ApproximatelyEquals(StateVector other, double tolerance = 1e-9)
        {
            if (other == null || other.QubitCount != QubitCount) return false;
            for (int i = 0; i < _amplitudes.Length; i++)
                if ((_amplitudes[i] - other._amplitudes[i]).Magnitude > tolerance) return false;
            return true;
        }

        /// <summary>
        /// Mierzy wszystkie kubity. Zwraca indeks stanu bazowego i kolapsuje do niego.
        /// </summary>
        public int MeasureAll(IRandomSource random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));

            double r = random.NextDouble();
            double accumulated = 0;
            int lastPossible = 0;

            for (int i = 0; i < _amplitudes.Length; i++)
            {
                double p = MagnitudeSquared(_amplitudes[i]);
                if (p <= 0) continue;

                lastPossible = i;
                accumulated += p;
                if (r < accumulated)
                {
                    CollapseTo(i);
                    return i;
                }
            }

            // Błędy zaokrągleń: suma może wyjść minimalnie poniżej r.
            CollapseTo(lastPossible);
            return lastPossible;
        }

        /// <summary>Przywraca stan |0…0⟩ (nowe przygotowanie układu).</summary>
        public void Reset()
        {
            Array.Clear(_amplitudes, 0, _amplitudes.Length);
            _amplitudes[0] = Complex.One;
        }

        public StateVector Clone() => new StateVector(QubitCount, (Complex[])_amplitudes.Clone());

        /// <summary>Etykieta stanu bazowego, np. "01" dla 2 kubitów i indeksu 1.</summary>
        public string BasisLabel(int basisIndex)
        {
            CheckBasisIndex(basisIndex);
            var chars = new char[QubitCount];
            for (int q = 0; q < QubitCount; q++)
                chars[QubitCount - 1 - q] = (basisIndex & (1 << q)) != 0 ? '1' : '0';
            return new string(chars);
        }

        private void CollapseTo(int basisIndex)
        {
            Array.Clear(_amplitudes, 0, _amplitudes.Length);
            _amplitudes[basisIndex] = Complex.One;
        }

        private void CheckQubit(int qubit)
        {
            if (qubit < 0 || qubit >= QubitCount)
                throw new ArgumentOutOfRangeException(nameof(qubit), $"Kubit {qubit} poza zakresem 0–{QubitCount - 1}.");
        }

        private void CheckBasisIndex(int basisIndex)
        {
            if (basisIndex < 0 || basisIndex >= _amplitudes.Length)
                throw new ArgumentOutOfRangeException(nameof(basisIndex));
        }

        private static double MagnitudeSquared(Complex c) => c.Real * c.Real + c.Imaginary * c.Imaginary;
    }
}
