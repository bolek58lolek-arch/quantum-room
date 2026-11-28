using System;
using QuantumRoom.Quantum;
using UnityEngine;
using UnityEngine.Events;

namespace QuantumRoom.Gameplay
{
    /// <summary>Wynik jednego pomiaru wraz z kontekstem potrzebnym do wyjaśnienia go graczowi.</summary>
    public readonly struct MeasurementOutcome
    {
        public int Result { get; }
        public bool Success { get; }
        /// <summary>false = mierzono stan już skolapsowany (ponowny pomiar bez przygotowania).</summary>
        public bool WasSuperposition { get; }
        public int Attempt { get; }

        public MeasurementOutcome(int result, bool success, bool wasSuperposition, int attempt)
        {
            Result = result;
            Success = success;
            WasSuperposition = wasSuperposition;
            Attempt = attempt;
        }
    }

    /// <summary>
    /// Łączy dane eksperymentu z rdzeniem kwantowym: przygotowuje stan, mierzy go
    /// i informuje resztę gry (terminal, drzwi) o wyniku.
    /// Wynik pochodzi z <see cref="StateVector.MeasureAll"/> – reguła Borna i kolaps stanu.
    /// </summary>
    public sealed class ExperimentController : MonoBehaviour
    {
        [SerializeField] private ExperimentDefinition definition;
        [SerializeField] private UnityEvent onSolved = new UnityEvent();

        private Circuit _circuit;
        private IRandomSource _random;

        public ExperimentDefinition Definition => definition;
        /// <summary>Obwód eksperymentu – w trybie edytora modyfikowany przez gracza.</summary>
        public Circuit Circuit => _circuit;
        public int ShotsRequired => Mathf.Max(1, definition.requiredShots);
        public StateVector State { get; private set; }
        public bool IsSolved { get; private set; }
        public int Attempts { get; private set; }

        public event Action<StateVector> StatePrepared;
        public event Action<MeasurementOutcome> Measured;

        private void Awake()
        {
            if (definition == null)
            {
                Debug.LogError("ExperimentController: brak przypisanej definicji eksperymentu.", this);
                enabled = false;
                return;
            }

            _random ??= new SystemRandomSource();
            _circuit = definition.BuildCircuit();
            PrepareSystem();
        }

        /// <summary>Podmiana losowania – np. w testach albo do debugowania.</summary>
        public void SetRandomSource(IRandomSource random) => _random = random ?? new SystemRandomSource();

        /// <summary>Przygotowuje układ od nowa: |0…0⟩ + bramki z definicji.</summary>
        public void PrepareSystem()
        {
            State = _circuit.Prepare(_random);
            StatePrepared?.Invoke(State);
        }

        public MeasurementOutcome Measure()
        {
            bool wasSuperposition = CountPossibleOutcomes(State) > 1;
            int result = State.Measure(0, _random);
            Attempts++;

            bool success = definition.IsSatisfiedBy(result);
            var outcome = new MeasurementOutcome(result, success, wasSuperposition, Attempts);

            Measured?.Invoke(outcome);
            if (success && !IsSolved)
            {
                IsSolved = true;
                onSolved.Invoke();
            }
            return outcome;
        }

        /// <summary>Po zmianie obwodu w edytorze – przelicza podgląd stanu.</summary>
        public void NotifyCircuitChanged() => PrepareSystem();

        /// <summary>
        /// Jeden pomiar serii: obwód przygotowany od nowa i zmierzony.
        /// 1 kubit → wynik 0/1; więcej kubitów → indeks stanu bazowego (np. 3 = |11⟩).
        /// Nie zgłasza wyniku – całą serię kończy <see cref="CompleteRun"/>.
        /// </summary>
        public int MeasureShot()
        {
            State = _circuit.Prepare(_random);
            return _circuit.QubitCount == 1 ? State.Measure(0, _random) : State.MeasureAll(_random);
        }

        /// <summary>Dokładne prawdopodobieństwa wszystkich wyników końcowego pomiaru.</summary>
        public double[] OutcomeProbabilities() => _circuit.OutcomeProbabilities();

        /// <summary>Ocena serii pomiarów wg trybu zamka (wszystkie zgodne albo rozkład w zakresie).</summary>
        public MeasurementOutcome CompleteRun(System.Collections.Generic.IReadOnlyList<int> results)
        {
            if (results == null || results.Count == 0) throw new ArgumentException("Pusta seria pomiarów.", nameof(results));

            Attempts++;
            bool success = definition.IsRunSuccessful(results);

            var outcome = new MeasurementOutcome(results[results.Count - 1], success, true, Attempts);
            Measured?.Invoke(outcome);
            if (success && !IsSolved)
            {
                IsSolved = true;
                onSolved.Invoke();
            }
            return outcome;
        }

        /// <summary>Dokładne P(1) przy końcowym pomiarze q0 dla obecnego obwodu.</summary>
        public double ProbabilityOfOne() => _circuit.ProbabilityOfOne(0);

        /// <summary>Prawdopodobieństwo wymaganego wyniku dla obecnego obwodu (bez pomiaru).</summary>
        public double RequiredResultProbability()
        {
            double pOne = _circuit.ProbabilityOfOne(0); // dokładnie, także z pomiarami pośrednimi
            return definition.requiredResult == 1 ? pOne : 1.0 - pOne;
        }

        private static int CountPossibleOutcomes(StateVector state)
        {
            int count = 0;
            double[] p = state.Probabilities();
            for (int i = 0; i < p.Length; i++)
                if (p[i] > 1e-12) count++;
            return count;
        }
    }
}
