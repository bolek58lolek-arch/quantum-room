using System;
using QuantumRoom.Quantum;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>Kroki obwodu dostępne w grze. M = pomiar w środku obwodu (nowe wartości tylko na końcu – enum jest serializowany jako liczba).</summary>
    /// <summary>Uf = orakulum funkcji f (czarna skrzynka): qubit = wyjście y, control = wejście x.</summary>
    public enum GateType { I, X, Z, H, M, R, CX, Uf }

    /// <summary>Jak zamek ocenia serię pomiarów.</summary>
    public enum LockMode
    {
        /// <summary>Każdy pomiar serii musi dać wymagany wynik.</summary>
        AllShotsMatch,
        /// <summary>Udział jedynek w serii musi trafić w zakres cel ± tolerancja.</summary>
        Distribution,
        /// <summary>Dwa kubity: w każdym pomiarze wyniki zgodne (00 albo 11) i w serii wystąpiły oba.</summary>
        Correlated,
        /// <summary>
        /// Orakulum: przy każdym pomiarze losowa funkcja f; q0 ma dać 0 dla stałej i 1 dla zbalansowanej.
        /// Wynik serii kodowany jako q0 | (tablica f &lt;&lt; 1).
        /// </summary>
        OracleClassification
    }

    [Serializable]
    public struct GateStepData
    {
        public GateType gate;
        /// <summary>Kubit docelowy.</summary>
        public int qubit;
        /// <summary>Kubit kontrolny – tylko dla CX.</summary>
        public int control;

        public GateStepData(GateType gate, int qubit, int control = 0)
        {
            this.gate = gate;
            this.qubit = qubit;
            this.control = control;
        }
    }

    /// <summary>Pozycja palety edytora: konkretna bramka na konkretnym kubicie (np. „H q1”, „CX 0→1”).</summary>
    [Serializable]
    public struct PaletteItem
    {
        public GateType gate;
        public int target;
        [Tooltip("Tylko CX: kubit kontrolny.")]
        public int control;

        public PaletteItem(GateType gate, int target, int control = 0)
        {
            this.gate = gate;
            this.target = target;
            this.control = control;
        }

        /// <summary>Napis na przycisku; <paramref name="multiQubit"/> = dopisz numer kubitu.</summary>
        public string Label(bool multiQubit) =>
            gate == GateType.CX ? $"CX {control}→{target}" : multiQubit ? $"{gate} q{target}" : gate.ToString();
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
        [Tooltip("Bramki na kubicie q0 – używane, gdy paleta (paletteItems) jest pusta.")]
        public GateType[] allowedGates = { GateType.X, GateType.H };
        [Tooltip("Pełna paleta z wyborem kubitów (wymagana przy 2 kubitach). Pusta = allowedGates na q0.")]
        public PaletteItem[] paletteItems = new PaletteItem[0];
        [Range(1, 5)] public int maxGates = 4;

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

        [Header("Komunikaty trybu korelacji (2 kubity)")]
        [Tooltip("{0} = wyniki, {1} = P(wyniki zgodne) %, {2} = splątanie %.")]
        [TextArea(3, 8)]
        public string correlatedSuccessText =
            "Wyniki: {0}. Za każdym razem zgodne, a mimo to losowe.\n" +
            "Każdy kubit z osobna daje 0 albo 1 po 50%, ale razem zawsze to samo. Splątanie: {2}%. Zamek odblokowany.";

        [Tooltip("{0} = wyniki, {1} = P(wyniki zgodne) %, {2} = splątanie %, {3} = liczba niezgodnych par.")]
        [TextArea(3, 8)]
        public string correlatedMismatchText =
            "Wyniki: {0}. Niezgodne pary: {3}.\n" +
            "Prawdopodobieństwo zgodnej pary dla tego obwodu: {1}%. Kubity zachowują się niezależnie – splątanie: {2}%.";

        [Tooltip("{0} = wyniki, {1} = P(wyniki zgodne) %, {2} = splątanie %.")]
        [TextArea(3, 8)]
        public string correlatedNoVarietyText =
            "Wyniki: {0}. Zgodne – ale zawsze takie same.\n" +
            "Zamek wymaga i 00, i 11: korelacja ma być losowa, nie ustalona z góry. Splątanie: {2}%.";

        [Header("Komunikaty trybu orakulum")]
        [Tooltip("{0} = liczba prób.")]
        [TextArea(3, 8)]
        public string oracleSuccessText =
            "Wszystkie {0} skrzynki rozpoznane – każda jednym zapytaniem.\n" +
            "q1 w stanie |−⟩ sprawił, że orakulum zapisało f(x) w fazie kubitu q0, a H zamieniła tę fazę w wynik. " +
            "To algorytm Deutscha: pierwszy dowód, że komputer kwantowy potrafi coś szybciej niż klasyczny. Zamek odblokowany.";

        [Tooltip("{0} = błędne, {1} = liczba prób, {2} = skuteczność obwodu na jedną skrzynkę %.")]
        [TextArea(3, 8)]
        public string oracleFailText =
            "Błędnie rozpoznane: {0} z {1}.\n" +
            "Twój obwód rozpoznaje losową skrzynkę z prawdopodobieństwem {2}%. Zamek wymaga pewności.";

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

        /// <summary>
        /// Ocena całej serii wg trybu zamka. Wyniki: dla 1 kubitu 0/1, dla wielu – indeks stanu bazowego
        /// (dla 2 kubitów: 0 = 00, 1 = 01, 2 = 10, 3 = 11).
        /// </summary>
        public bool IsRunSuccessful(System.Collections.Generic.IReadOnlyList<int> results)
        {
            if (lockMode == LockMode.OracleClassification)
            {
                foreach (int r in results)
                    if (!IsOracleAnswerCorrect(r)) return false;
                return true;
            }

            if (lockMode == LockMode.Correlated)
            {
                bool saw00 = false, saw11 = false;
                foreach (int r in results)
                {
                    if (r == 0) saw00 = true;
                    else if (r == 3) saw11 = true;
                    else return false; // 01 albo 10 – wyniki niezgodne
                }
                return saw00 && saw11;
            }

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
                    AddStep(circuit, step.gate, step.qubit, step.control);
            if (lockedSuffix != null)
                foreach (var step in lockedSuffix)
                    AddStep(circuit, step.gate, step.qubit, step.control);
            return circuit;
        }

        /// <summary>Tryb orakulum: wynik zakodowany jako q0 | (tablica f &lt;&lt; 1) – czy q0 poprawnie sklasyfikował f?</summary>
        public static bool IsOracleAnswerCorrect(int encoded)
        {
            int q0 = encoded & 1;
            int table = encoded >> 1;
            return q0 == (OracleFunctions.IsBalanced(table) ? 1 : 0);
        }

        /// <summary>Czy obwód eksperymentu zawiera orakulum (przygotowane albo w stałym końcu).</summary>
        public bool HasOracle
        {
            get
            {
                if (preparedCircuit != null) foreach (var s in preparedCircuit) if (s.gate == GateType.Uf) return true;
                if (lockedSuffix != null) foreach (var s in lockedSuffix) if (s.gate == GateType.Uf) return true;
                return false;
            }
        }

        /// <summary>Paleta edytora: paletteItems albo (gdy pusta) allowedGates na kubicie q0.</summary>
        public PaletteItem[] GetPalette()
        {
            if (paletteItems != null && paletteItems.Length > 0) return paletteItems;
            var gates = allowedGates ?? new GateType[0];
            var items = new PaletteItem[gates.Length];
            for (int i = 0; i < gates.Length; i++) items[i] = new PaletteItem(gates[i], 0);
            return items;
        }

        /// <summary>Liczba zablokowanych (przygotowanych przez grę) kroków na początku obwodu.</summary>
        public int LockedStepCount =>
            playerCanEditCircuit && lockPreparedGates && preparedCircuit != null ? preparedCircuit.Length : 0;

        /// <summary>Liczba zablokowanych kroków na końcu obwodu.</summary>
        public int LockedSuffixCount => lockedSuffix != null ? lockedSuffix.Length : 0;

        /// <summary>Dodaje krok na końcu obwodu – bramkę albo pomiar pośredni (M).</summary>
        public static void AddStep(Circuit circuit, GateType type, int qubit, int control = 0) =>
            InsertStep(circuit, circuit.Steps.Count, type, qubit, control);

        /// <summary>Wstawia krok na pozycję <paramref name="index"/> (CX używa <paramref name="control"/>).</summary>
        public static void InsertStep(Circuit circuit, int index, GateType type, int qubit, int control = 0)
        {
            switch (type)
            {
                case GateType.M: circuit.InsertMeasurement(index, qubit); break;
                case GateType.CX: circuit.InsertControlled(index, Gates.X, control, qubit); break;
                case GateType.Uf: circuit.InsertOracle(index, OracleFunctions.ConstantZero, control, qubit); break;
                default: circuit.Insert(index, ToGate(type), qubit); break;
            }
        }

        public static Gate ToGate(GateType type) => type switch
        {
            GateType.I => Gates.I,
            GateType.X => Gates.X,
            GateType.Z => Gates.Z,
            GateType.H => Gates.H,
            GateType.R => Gates.R,
            GateType.M => throw new ArgumentException("M to pomiar, nie bramka – użyj AddStep.", nameof(type)),
            GateType.CX => throw new ArgumentException("CX to bramka kontrolowana – użyj AddStep z kubitem kontrolnym.", nameof(type)),
            GateType.Uf => throw new ArgumentException("Uf to orakulum – użyj AddStep.", nameof(type)),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }
}
