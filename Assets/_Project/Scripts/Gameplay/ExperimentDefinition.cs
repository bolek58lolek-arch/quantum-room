using System;
using QuantumRoom.Quantum;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>Kroki obwodu dostępne w grze. M = pomiar w środku obwodu (nowe wartości tylko na końcu – enum jest serializowany jako liczba).</summary>
    public enum GateType { I, X, Z, H, M, R }

    /// <summary>Jak zamek ocenia serię pomiarów.</summary>
    public enum LockMode
    {
        /// <summary>Każdy pomiar serii musi dać wymagany wynik.</summary>
        AllShotsMatch,
        /// <summary>Udział jedynek w serii musi trafić w zakres cel ± tolerancja.</summary>
        Distribution
    }

    [Serializable]
    public struct GateStepData
    {
        public GateType gate;
        public int qubit;

        public GateStepData(GateType gate, int qubit)
        {
            this.gate = gate;
            this.qubit = qubit;
        }
    }

    /// <summary>
    /// Dane jednego eksperymentu: teksty terminala, przygotowany obwód i warunek zamka.
    /// Nowy eksperyment = nowy asset (Create → Quantum Room → Experiment), bez zmian w kodzie.
    /// </summary>
    [CreateAssetMenu(menuName = "Quantum Room/Experiment", fileName = "Experiment")]
    public sealed class ExperimentDefinition : ScriptableObject
    {
        [Header("Nagłówek")]
        public string code = "EKSPERYMENT 01";
        public string title = "SUPERPOZYCJA";
        public string bootMessage = "Układ został przygotowany. Wykonaj pomiar, aby poznać jego wynik.";

        [Header("Opis eksperymentu")]
        [TextArea(4, 10)]
        public string intro =
            "Kubit przygotowano bramką H (Hadamarda) ze stanu |0⟩. Jest teraz w superpozycji " +
            "stanów |0⟩ i |1⟩ – to nie jest ukryty, już wylosowany wynik. Do chwili pomiaru " +
            "stan opisują obie amplitudy jednocześnie.\n" +
            "Zamek drzwi przyjmie wynik 0.";

        [Tooltip("Symboliczny zapis przygotowanego stanu.")]
        public string stateSymbol = "|ψ⟩ = (|0⟩ + |1⟩) / √2";

        [Header("Obwód")]
        [Range(1, 4)] public int qubitCount = 1;
        public GateStepData[] preparedCircuit = { new GateStepData(GateType.H, 0) };
        [Tooltip("true = gracz układa obwód w edytorze (terminal z paletą bramek).")]
        public bool playerCanEditCircuit;
        [Tooltip("W trybie edytora bramki z preparedCircuit są zablokowane (gracz dokłada kolejne, nie może ich usunąć).")]
        public bool lockPreparedGates = true;
        [Tooltip("Zablokowane bramki zawsze na końcu obwodu – gracz wstawia swoje przed nimi (np. H [ _ ] H).")]
        public GateStepData[] lockedSuffix = new GateStepData[0];

        [Header("Edytor obwodów")]
        public GateType[] allowedGates = { GateType.X, GateType.H };
        [Range(1, 4)] public int maxGates = 4;

        [Header("Zamek")]
        [Tooltip("Wynik pomiaru kubitu q0, który otwiera drzwi.")]
        public int requiredResult = 0;
        [Tooltip("Liczba pomiarów w serii (każdy na świeżo przygotowanym obwodzie).")]
        [Range(1, 200)] public int requiredShots = 1;
        public LockMode lockMode = LockMode.AllShotsMatch;
        [Tooltip("Tryb Distribution: docelowy udział jedynek (0–1).")]
        [Range(0f, 1f)] public float targetOneFraction = 0.75f;
        [Tooltip("Tryb Distribution: dopuszczalne odchylenie udziału (0–1).")]
        [Range(0f, 0.5f)] public float fractionTolerance = 0.1f;

        [Header("Komunikaty trybu rozkładu")]
        [Tooltip("{0} = jedynki, {1} = pomiary, {2} = udział %, {3}–{4} = zakres celu %, {5} = P(1) obwodu %.")]
        [TextArea(3, 8)]
        public string distributionSuccessText =
            "Jedynki: {0} z {1} ({2}%). Cel: {3}–{4}%.\n" +
            "Obwód daje 1 z prawdopodobieństwem {5}%. Pojedynczy pomiar jest losowy, ale seria odsłania rozkład. Zamek odblokowany.";

        [Tooltip("{0}–{5} jak wyżej, {6} = szansa, że seria tego obwodu trafi w cel %.")]
        [TextArea(3, 8)]
        public string distributionFailText =
            "Jedynki: {0} z {1} ({2}%). Cel: {3}–{4}%.\n" +
            "Twój obwód daje 1 z prawdopodobieństwem {5}%. Szansa, że seria trafi w cel: {6}%.";

        [TextArea(2, 4)]
        public string fluctuationText = "Obwód jest dobry – to fluktuacja statystyczna. Uruchom serię ponownie.";
        [Tooltip("{0} = docelowy udział %.")]
        [TextArea(2, 4)]
        public string adjustCircuitText = "Zmień obwód tak, aby P(1) było bliżej {0}%.";

        [Header("Komunikaty serii pomiarów (edytor)")]
        [Tooltip("{0} = wyniki, {1} = P(wymagany wynik) w %.")]
        [TextArea(3, 8)]
        public string runCertainText =
            "Wyniki: {0}. Każdy pomiar dał wymagany wynik.\n" +
            "Obwód daje go z prawdopodobieństwem {1}% – to nie szczęście, to pewność. Zamek odblokowany.";

        [Tooltip("{0} = wyniki, {1} = P(wymagany wynik) w %, {2} = szansa na całą serię w %.")]
        [TextArea(3, 8)]
        public string runLuckyText =
            "Wyniki: {0}. Zamek przyjął serię.\n" +
            "Ale pojedynczy pomiar dawał wymagany wynik tylko z prawdopodobieństwem {1}% – " +
            "szansa na całą serię wynosiła {2}%. Tym razem dopisało szczęście.";

        [Tooltip("{0} = wyniki, {1} = P(wymagany wynik) w %, {2} = szansa na całą serię w %, {3} = liczba pomiarów, {4} = wymagany wynik.")]
        [TextArea(3, 8)]
        public string runFailText =
            "Wyniki: {0}. Zamek wymaga wyniku {4} w {3} kolejnych pomiarach.\n" +
            "P(wynik {4}) w jednym pomiarze: {1}%. Szansa na całą serię: {2}%.\n" +
            "Zmień obwód tak, aby wynik był pewny.";

        [TextArea(2, 6)]
        public string hintText = "Wskazówka: bramka H daje 50/50. Która bramka zamienia |0⟩ na |1⟩ z pewnością?";
        [Tooltip("Po ilu nieudanych seriach pokazać wskazówkę (0 = nigdy).")]
        public int hintAfterFailures = 2;

        [Header("Komunikaty po pomiarze")]
        [TextArea(3, 8)]
        public string successText =
            "Wynik: 0. Stan kubitu skolapsował do |0⟩.\n" +
            "Ten wynik miał prawdopodobieństwo 50%. Zamek przyjął pomiar – drzwi odblokowane.";

        [Tooltip("{0} = otrzymany wynik, {1} = wymagany wynik.")]
        [TextArea(3, 8)]
        public string failureText =
            "Wynik: {0}. Stan kubitu skolapsował do |{0}⟩.\n" +
            "Oba wyniki były równie prawdopodobne – tym razem wypadło {0}. Zamek wymaga wyniku {1}.\n" +
            "Pomiar zniszczył superpozycję. Zmierz ponownie albo przygotuj układ od nowa.";

        [Tooltip("{0} = otrzymany wynik.")]
        [TextArea(3, 8)]
        public string repeatMeasurementText =
            "Ponowny pomiar: znowu {0}.\n" +
            "Po pierwszym pomiarze kubit nie jest już w superpozycji – jest w stanie |{0}⟩, " +
            "więc każdy kolejny pomiar da ten sam wynik. Aby znów mieć szansę 50/50, " +
            "trzeba przygotować układ od nowa.";

        [TextArea(3, 8)]
        public string preparedAgainText =
            "Układ przygotowany ponownie: |0⟩ → H → |ψ⟩.\n" +
            "To nowa superpozycja, a nie powtórka poprzedniego losowania.";

        public bool IsSatisfiedBy(int result) => result == requiredResult;

        /// <summary>Tryb Distribution: akceptowany zakres liczby jedynek w serii.</summary>
        public (int min, int max) AcceptedOnesRange() =>
            Statistics.AcceptedCountRange(Mathf.Max(1, requiredShots), targetOneFraction, fractionTolerance);

        /// <summary>Ocena całej serii wg trybu zamka.</summary>
        public bool IsRunSuccessful(System.Collections.Generic.IReadOnlyList<int> results)
        {
            if (lockMode == LockMode.Distribution)
            {
                int ones = 0;
                foreach (int r in results) ones += r;
                var (min, max) = Statistics.AcceptedCountRange(results.Count, targetOneFraction, fractionTolerance);
                return ones >= min && ones <= max;
            }

            foreach (int r in results)
                if (!IsSatisfiedBy(r)) return false;
            return true;
        }

        public Circuit BuildCircuit()
        {
            var circuit = new Circuit(qubitCount);
            if (preparedCircuit != null)
                foreach (var step in preparedCircuit)
                    AddStep(circuit, step.gate, step.qubit);
            if (lockedSuffix != null)
                foreach (var step in lockedSuffix)
                    AddStep(circuit, step.gate, step.qubit);
            return circuit;
        }

        /// <summary>Liczba zablokowanych (przygotowanych przez grę) kroków na początku obwodu.</summary>
        public int LockedStepCount =>
            playerCanEditCircuit && lockPreparedGates && preparedCircuit != null ? preparedCircuit.Length : 0;

        /// <summary>Liczba zablokowanych kroków na końcu obwodu.</summary>
        public int LockedSuffixCount => lockedSuffix != null ? lockedSuffix.Length : 0;

        /// <summary>Dodaje krok na końcu obwodu – bramkę albo pomiar pośredni (M).</summary>
        public static void AddStep(Circuit circuit, GateType type, int qubit) =>
            InsertStep(circuit, circuit.Steps.Count, type, qubit);

        /// <summary>Wstawia krok na pozycję <paramref name="index"/>.</summary>
        public static void InsertStep(Circuit circuit, int index, GateType type, int qubit)
        {
            if (type == GateType.M) circuit.InsertMeasurement(index, qubit);
            else circuit.Insert(index, ToGate(type), qubit);
        }

        public static Gate ToGate(GateType type) => type switch
        {
            GateType.I => Gates.I,
            GateType.X => Gates.X,
            GateType.Z => Gates.Z,
            GateType.H => Gates.H,
            GateType.R => Gates.R,
            GateType.M => throw new ArgumentException("M to pomiar, nie bramka – użyj AddStep.", nameof(type)),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }
}
