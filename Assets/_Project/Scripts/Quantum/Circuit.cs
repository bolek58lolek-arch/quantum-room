using System;
using System.Collections.Generic;

namespace QuantumRoom.Quantum
{
    /// <summary>
    /// Jeden krok obwodu: bramka na kubicie, bramka kontrolowana (np. CX) albo pomiar pośredni.
    /// </summary>
    public readonly struct GateStep
    {
        public Gate Gate { get; }
        /// <summary>Kubit docelowy (dla pomiaru – mierzony kubit).</summary>
        public int Qubit { get; }
        /// <summary>Kubit kontrolny albo −1, gdy krok nie jest kontrolowany.</summary>
        public int Control { get; }

        public bool IsMeasurement => Gate == null;
        public bool IsControlled => Gate != null && Control >= 0;
        public string Name => IsMeasurement ? "M" : IsControlled ? "C" + Gate.Name : Gate.Name;

        public GateStep(Gate gate, int qubit)
        {
            Gate = gate ?? throw new ArgumentNullException(nameof(gate));
            Qubit = qubit;
            Control = -1;
        }

        private GateStep(Gate gate, int qubit, int control)
        {
            Gate = gate;
            Qubit = qubit;
            Control = control;
        }

        /// <summary>Pomiar kubitu w środku obwodu – kolapsuje stan, dalsze bramki działają na wynik.</summary>
        public static GateStep Measurement(int qubit) => new GateStep(null, qubit, -1);

        /// <summary>Bramka kontrolowana: <paramref name="gate"/> na <paramref name="target"/>, gdy <paramref name="control"/> = 1.</summary>
        public static GateStep Controlled(Gate gate, int control, int target)
        {
            if (gate == null) throw new ArgumentNullException(nameof(gate));
            if (control < 0) throw new ArgumentOutOfRangeException(nameof(control));
            if (control == target) throw new ArgumentException("Kubit kontrolny i docelowy muszą być różne.");
            return new GateStep(gate, target, control);
        }

        /// <summary>Czy krok dotyczy danego kubitu (jako cel, kontrola albo pomiar).</summary>
        public bool Touches(int qubit) => Qubit == qubit || (IsControlled && Control == qubit);

        public override string ToString() =>
            IsControlled ? $"{Name}(q{Control}→q{Qubit})" : $"{Name}(q{Qubit})";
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
            if (step.IsControlled) state.ApplyControlled(step.Gate, step.Control, step.Qubit);
            else state.Apply(step.Gate, step.Qubit);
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
