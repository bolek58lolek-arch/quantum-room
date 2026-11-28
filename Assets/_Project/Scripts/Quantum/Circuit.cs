using System;
using System.Collections.Generic;

namespace QuantumRoom.Quantum
{
    public enum StepKind { Gate, Controlled, Measurement, Oracle }

    /// <summary>
    /// Jeden krok obwodu: bramka na kubicie, bramka kontrolowana (np. CX), pomiar pośredni
    /// albo orakulum funkcji f (czarna skrzynka algorytmu Deutscha).
    /// </summary>
    public readonly struct GateStep
    {
        public StepKind Kind { get; }
        public Gate Gate { get; }
        /// <summary>Kubit docelowy (pomiar: mierzony kubit; orakulum: kubit wyjściowy y).</summary>
        public int Qubit { get; }
        /// <summary>Kubit kontrolny (orakulum: wejściowy x) albo −1.</summary>
        public int Control { get; }
        /// <summary>Orakulum: tablica funkcji (bit 0 = f(0), bit 1 = f(1)).</summary>
        public int OracleTable { get; }

        public bool IsMeasurement => Kind == StepKind.Measurement;
        public bool IsControlled => Kind == StepKind.Controlled;
        public bool IsOracle => Kind == StepKind.Oracle;
        /// <summary>Krok działający na dwóch kubitach (rysowany z pionową linią).</summary>
        public bool IsTwoQubit => IsControlled || IsOracle;

        public string Name => Kind switch
        {
            StepKind.Measurement => "M",
            StepKind.Controlled => "C" + Gate.Name,
            StepKind.Oracle => "Uf",
            _ => Gate.Name
        };

        public GateStep(Gate gate, int qubit)
        {
            Gate = gate ?? throw new ArgumentNullException(nameof(gate));
            Kind = StepKind.Gate;
            Qubit = qubit;
            Control = -1;
            OracleTable = 0;
        }

        private GateStep(StepKind kind, Gate gate, int qubit, int control, int table)
        {
            Kind = kind;
            Gate = gate;
            Qubit = qubit;
            Control = control;
            OracleTable = table;
        }

        /// <summary>Pomiar kubitu w środku obwodu – kolapsuje stan, dalsze bramki działają na wynik.</summary>
        public static GateStep Measurement(int qubit) => new GateStep(StepKind.Measurement, null, qubit, -1, 0);

        /// <summary>Bramka kontrolowana: <paramref name="gate"/> na <paramref name="target"/>, gdy <paramref name="control"/> = 1.</summary>
        public static GateStep Controlled(Gate gate, int control, int target)
        {
            if (gate == null) throw new ArgumentNullException(nameof(gate));
            if (control < 0) throw new ArgumentOutOfRangeException(nameof(control));
            if (control == target) throw new ArgumentException("Kubit kontrolny i docelowy muszą być różne.");
            return new GateStep(StepKind.Controlled, gate, target, control, 0);
        }

        /// <summary>Orakulum |x, y⟩ → |x, y ⊕ f(x)⟩.</summary>
        public static GateStep Oracle(int table, int input, int output)
        {
            if (table < 0 || table > 3) throw new ArgumentOutOfRangeException(nameof(table));
            if (input < 0) throw new ArgumentOutOfRangeException(nameof(input));
            if (input == output) throw new ArgumentException("Kubit wejściowy i wyjściowy orakulum muszą być różne.");
            return new GateStep(StepKind.Oracle, null, output, input, table);
        }

        /// <summary>Ten sam krok z inną funkcją orakulum (dla innych kroków – bez zmian).</summary>
        public GateStep WithOracleTable(int table) => IsOracle ? Oracle(table, Control, Qubit) : this;

        /// <summary>Czy krok dotyczy danego kubitu.</summary>
        public bool Touches(int qubit) => Qubit == qubit || (IsTwoQubit && Control == qubit);

        public override string ToString() =>
            IsTwoQubit ? $"{Name}(q{Control}→q{Qubit})" : $"{Name}(q{Qubit})";
    }

    /// <summary>Funkcje f: {0,1} → {0,1} dla orakulum Deutscha (tablica: bit 0 = f(0), bit 1 = f(1)).</summary>
    public static class OracleFunctions
    {
        public const int ConstantZero = 0b00;
        public const int Negation = 0b01;   // f(x) = 1 − x
        public const int Identity = 0b10;   // f(x) = x
        public const int ConstantOne = 0b11;

        public static readonly int[] All = { ConstantZero, ConstantOne, Identity, Negation };

        public static bool IsBalanced(int table) => table == Identity || table == Negation;

        public static string Describe(int table) => table switch
        {
            ConstantZero => "f = 0",
            ConstantOne => "f = 1",
            Identity => "f(x) = x",
            Negation => "f(x) = 1−x",
            _ => "?"
        };
    }

    /// <summary>Gałąź obwodu z pomiarami pośrednimi: możliwy stan i jego prawdopodobieństwo.</summary>
    public readonly struct CircuitBranch
    {
        public StateVector State { get; }
        public double Probability { get; }

        public CircuitBranch(StateVector state, double probability)
        {
            State = state;
            Probability = probability;
        }
    }

    /// <summary>
    /// Obwód kwantowy: sekwencja kroków (bramki, bramki kontrolowane, pomiary pośrednie) na osi czasu.
    /// </summary>
    public sealed class Circuit
    {
        private const double BranchEpsilon = 1e-12;

        private readonly List<GateStep> _steps = new List<GateStep>();

        public int QubitCount { get; }
        public IReadOnlyList<GateStep> Steps => _steps;
        public bool HasMeasurements => _steps.Exists(s => s.IsMeasurement);

        public Circuit(int qubitCount)
        {
            if (qubitCount < 1 || qubitCount > StateVector.MaxQubits)
                throw new ArgumentOutOfRangeException(nameof(qubitCount));
            QubitCount = qubitCount;
        }

        // ───────────── Budowa ─────────────

        public Circuit Add(Gate gate, int qubit = 0) => Insert(_steps.Count, gate, qubit);
        public Circuit AddMeasurement(int qubit = 0) => InsertMeasurement(_steps.Count, qubit);
        public Circuit AddControlled(Gate gate, int control, int target) => InsertControlled(_steps.Count, gate, control, target);

        /// <summary>Wstawia bramkę na pozycję <paramref name="index"/> (0 = początek, Count = koniec).</summary>
        public Circuit Insert(int index, Gate gate, int qubit = 0)
        {
            CheckQubit(qubit);
            _steps.Insert(index, new GateStep(gate, qubit));
            return this;
        }

        public Circuit InsertMeasurement(int index, int qubit = 0)
        {
            CheckQubit(qubit);
            _steps.Insert(index, GateStep.Measurement(qubit));
            return this;
        }

        public Circuit InsertControlled(int index, Gate gate, int control, int target)
        {
            CheckQubit(control);
            CheckQubit(target);
            _steps.Insert(index, GateStep.Controlled(gate, control, target));
            return this;
        }

        public Circuit AddOracle(int table, int input, int output) => InsertOracle(_steps.Count, table, input, output);

        public Circuit InsertOracle(int index, int table, int input, int output)
        {
            CheckQubit(input);
            CheckQubit(output);
            _steps.Insert(index, GateStep.Oracle(table, input, output));
            return this;
        }

        public bool HasOracle => _steps.Exists(s => s.IsOracle);

        /// <summary>Podmienia funkcję we wszystkich krokach orakulum (np. losowa skrzynka przy każdym pomiarze).</summary>
        public void SetOracleTable(int table)
        {
            for (int i = 0; i < _steps.Count; i++)
                if (_steps[i].IsOracle) _steps[i] = _steps[i].WithOracleTable(table);
        }

        public void RemoveAt(int index) => _steps.RemoveAt(index);
        public void Clear() => _steps.Clear();

        // ───────────── Symulacja ─────────────

        /// <summary>Przygotowuje układ bez pomiarów pośrednich: start od |0…0⟩ i wszystkie bramki.</summary>
        public StateVector Prepare()
        {
            if (HasMeasurements)
                throw new InvalidOperationException("Obwód zawiera pomiar pośredni – użyj Prepare(IRandomSource).");
            return Prepare(null);
        }

        /// <summary>Przygotowuje układ; pomiary pośrednie losują wynik z <paramref name="random"/>.</summary>
        public StateVector Prepare(IRandomSource random)
        {
            var state = new StateVector(QubitCount);
            foreach (var step in _steps)
            {
                if (step.IsMeasurement)
                {
                    if (random == null) throw new ArgumentNullException(nameof(random), "Pomiar pośredni wymaga źródła losowości.");
                    state.Measure(step.Qubit, random);
                }
                else
                {
                    ApplyUnitary(state, step);
                }
            }
            return state;
        }

        /// <summary>
        /// Stan po każdym kroku (indeks 0 = stan początkowy). Tylko dla obwodów bez pomiarów pośrednich –
        /// w przeciwnym razie użyj <see cref="BranchHistory"/>.
        /// </summary>
        public IReadOnlyList<StateVector> PrepareWithHistory()
        {
            if (HasMeasurements)
                throw new InvalidOperationException("Obwód zawiera pomiar pośredni – użyj BranchHistory().");

            var history = new List<StateVector>(_steps.Count + 1);
            var state = new StateVector(QubitCount);
            history.Add(state.Clone());
            foreach (var step in _steps)
            {
                ApplyUnitary(state, step);
                history.Add(state.Clone());
            }
            return history;
        }

        /// <summary>
        /// Dokładny opis obwodu z pomiarami pośrednimi: po każdym kroku lista możliwych stanów
        /// z prawdopodobieństwami (pomiar rozgałęzia stan na wynik 0 i 1). Bez pomiarów – zawsze jedna gałąź.
        /// Identyczne stany są scalane.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<CircuitBranch>> BranchHistory()
        {
            var history = new List<IReadOnlyList<CircuitBranch>>(_steps.Count + 1);
            var current = new List<CircuitBranch> { new CircuitBranch(new StateVector(QubitCount), 1.0) };
            history.Add(current);

            foreach (var step in _steps)
            {
                var next = new List<CircuitBranch>();
                foreach (var branch in current)
                {
                    if (step.IsMeasurement)
                    {
                        double pOne = branch.State.ProbabilityOfOne(step.Qubit);
                        for (int outcome = 0; outcome <= 1; outcome++)
                        {
                            double p = outcome == 1 ? pOne : 1.0 - pOne;
                            if (p <= BranchEpsilon) continue;
                            var collapsed = branch.State.Clone();
                            collapsed.Collapse(step.Qubit, outcome);
                            AddMerged(next, collapsed, branch.Probability * p);
                        }
                    }
                    else
                    {
                        var s = branch.State.Clone();
                        ApplyUnitary(s, step);
                        AddMerged(next, s, branch.Probability);
                    }
                }
                history.Add(next);
                current = next;
            }
            return history;
        }

        /// <summary>Gałęzie po całym obwodzie.</summary>
        public IReadOnlyList<CircuitBranch> FinalBranches()
        {
            var history = BranchHistory();
            return history[history.Count - 1];
        }

        /// <summary>Dokładne P(wynik 1) przy pomiarze kubitu na końcu obwodu (uwzględnia pomiary pośrednie).</summary>
        public double ProbabilityOfOne(int qubit)
        {
            CheckQubit(qubit);
            double p = 0;
            foreach (var branch in FinalBranches())
                p += branch.Probability * branch.State.ProbabilityOfOne(qubit);
            return p;
        }

        /// <summary>Dokładne prawdopodobieństwa wszystkich wyników pomiaru wszystkich kubitów na końcu obwodu.</summary>
        public double[] OutcomeProbabilities()
        {
            var result = new double[1 << QubitCount];
            foreach (var branch in FinalBranches())
                for (int i = 0; i < result.Length; i++)
                    result[i] += branch.Probability * branch.State.Probability(i);
            return result;
        }

        public override string ToString() => _steps.Count == 0 ? "(pusty obwód)" : string.Join(" → ", _steps);

        private static void ApplyUnitary(StateVector state, GateStep step)
        {
            switch (step.Kind)
            {
                case StepKind.Controlled: state.ApplyControlled(step.Gate, step.Control, step.Qubit); break;
                case StepKind.Oracle: state.ApplyOracle(step.OracleTable, step.Control, step.Qubit); break;
                default: state.Apply(step.Gate, step.Qubit); break;
            }
        }

        private static void AddMerged(List<CircuitBranch> branches, StateVector state, double probability)
        {
            for (int i = 0; i < branches.Count; i++)
            {
                if (branches[i].State.ApproximatelyEquals(state))
                {
                    branches[i] = new CircuitBranch(branches[i].State, branches[i].Probability + probability);
                    return;
                }
            }
            branches.Add(new CircuitBranch(state, probability));
        }

        private void CheckQubit(int qubit)
        {
            if (qubit < 0 || qubit >= QubitCount)
                throw new ArgumentOutOfRangeException(nameof(qubit));
        }
    }
}
