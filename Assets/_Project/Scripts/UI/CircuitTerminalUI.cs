using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using QuantumRoom.Gameplay;
using QuantumRoom.Quantum;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Terminal z edytorem obwodów dla 1 lub 2 kubitów.
    ///
    /// Siatka: wiersz = kubit, kolumna = krok obwodu. Kliknięcie dowolnej komórki kolumny usuwa jej krok.
    /// CX rysowany jako ● (kontrola) i ⊕ (cel) połączone pionową linią. Podgląd: stan po każdym kroku,
    /// prawdopodobieństwa wszystkich wyników i (dla 2 kubitów) miara splątania.
    /// Tryby zamka: seria zgodnych wyników, rozkład (histogram) i korelacja dwóch kubitów.
    /// </summary>
    public sealed class CircuitTerminalUI : MonoBehaviour
    {
        [SerializeField] private ExperimentController experiment;
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Teksty")]
        [SerializeField] private TMP_Text headerRight;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text entanglementText;
        [SerializeField] private TMP_Text resultsText;
        [SerializeField] private TMP_Text lockText;
        [SerializeField] private TMP_Text legend;
        [SerializeField] private TMP_Text footer;

        [Header("Obwód (siatka: kubit × kolumna, indeks = kubit · kolumny + kolumna)")]
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private TMP_Text[] slotLabels;
        [SerializeField] private TMP_Text[] columnLabels;
        [SerializeField] private GameObject[] controlLines;

        [Header("Paleta")]
        [SerializeField] private Button[] paletteButtons;
        [SerializeField] private TMP_Text[] paletteLabels;

        [Header("Prawdopodobieństwa (po jednym pasku na wynik)")]
        [SerializeField] private RectTransform[] barFills;
        [SerializeField] private TMP_Text[] barPercents;

        [Header("Przyciski")]
        [SerializeField] private Button runButton;
        [SerializeField] private TMP_Text runLabel;
        [SerializeField] private Button clearButton;
        [Tooltip("Tylko dla obwodów z orakulum: przełącza funkcję f pokazywaną w podglądzie.")]
        [SerializeField] private Button oracleButton;
        [SerializeField] private TMP_Text oracleLabel;

        [Header("Dźwięk")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip typeClip;
        [SerializeField] private AudioClip beepClip;
        [SerializeField] private AudioClip confirmClip;
        [SerializeField] private AudioClip measureClip;
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip failClip;

        [Header("Tempo")]
        [SerializeField] private float charsPerSecond = 90f;
        [SerializeField] private float shotDuration = 0.7f;
        [Tooltip("Łączny czas animacji serii w trybie Distribution (s).")]
        [SerializeField] private float distributionRunTime = 3f;
        [SerializeField] private int histogramWidth = 16;

        [Header("Kolory")]
        [SerializeField] private Color accent = new Color(0.45f, 1f, 0.65f);
        [SerializeField] private Color warning = new Color(1f, 0.7f, 0.25f);
        [SerializeField] private Color dim = new Color(0.25f, 0.55f, 0.38f);
        [SerializeField] private Color oracleColor = new Color(0.8f, 0.6f, 1f);

        private static readonly Dictionary<GateType, string> GateDescriptions = new Dictionary<GateType, string>
        {
            { GateType.X, "zamienia |0⟩ ↔ |1⟩" },
            { GateType.H, "superpozycja: |0⟩ → |+⟩" },
            { GateType.Z, "odwraca fazę: |1⟩ → −|1⟩" },
            { GateType.I, "nic nie zmienia" },
            { GateType.M, "pomiar w środku obwodu" },
            { GateType.R, "obrót o 60°: z |0⟩ daje 25% jedynek" },
            { GateType.CX, "odwraca cel ⊕, gdy kontrola ● = 1" },
            { GateType.Uf, "czarna skrzynka: |x,y⟩ → |x, y⊕f(x)⟩" },
        };

        private PaletteItem[] _palette;
        private int _wires;
        private int _columns;
        private int _locked;
        private int _suffix;
        private bool _booted;
        private bool _focused;
        private bool _busy = true;
        private int _failures;
        private Coroutine _typing;
        private Coroutine _bars;

        private ExperimentDefinition Def => experiment.Definition;
        private Circuit Circuit => experiment.Circuit;
        private static CultureInfo Inv => CultureInfo.InvariantCulture;

        private void Awake()
        {
            if (canvas != null && canvas.worldCamera == null) canvas.worldCamera = Camera.main;

            _wires = Mathf.Max(1, Def.qubitCount);
            _columns = slotButtons.Length / _wires;
            _locked = Def.LockedStepCount;
            _suffix = Def.LockedSuffixCount;
            _palette = Def.GetPalette();

            for (int i = 0; i < paletteButtons.Length; i++)
            {
                bool used = i < _palette.Length;
                paletteButtons[i].gameObject.SetActive(used);
                if (!used) continue;

                PaletteItem item = _palette[i];
                paletteLabels[i].text = item.Label(_wires > 1);
                paletteButtons[i].onClick.AddListener(() => AddStep(item));
            }

            for (int i = 0; i < slotButtons.Length; i++)
            {
                int column = i % _columns;
                slotButtons[i].onClick.AddListener(() => RemoveStep(column));
            }

            runButton.onClick.AddListener(() =>
            {
                Play(confirmClip);
                switch (Def.lockMode)
                {
                    case LockMode.Distribution: StartCoroutine(RunDistribution()); break;
                    case LockMode.Correlated: StartCoroutine(RunCorrelated()); break;
                    case LockMode.OracleClassification: StartCoroutine(RunOracle()); break;
                    default: StartCoroutine(RunSeries()); break;
                }
            });
            clearButton.onClick.AddListener(ClearCircuit);

            if (oracleButton != null)
            {
                // Z definicji, nie z experiment.Circuit – ExperimentController.Awake mógł się jeszcze nie wykonać
                // (kolejność Awake nie jest gwarantowana; wcześniej dawało to NullReferenceException w komorze 07).
                bool hasOracle = Def.HasOracle;
                oracleButton.gameObject.SetActive(hasOracle);
                if (hasOracle) oracleButton.onClick.AddListener(CyclePreviewOracle);
            }
        }

        /// <summary>Przełącza funkcję f w podglądzie: f=0 → f=1 → f(x)=x → f(x)=1−x.</summary>
        private void CyclePreviewOracle()
        {
            if (_busy) return;
            int index = System.Array.IndexOf(OracleFunctions.All, experiment.PreviewOracle);
            int next = OracleFunctions.All[(index + 1) % OracleFunctions.All.Length];
            experiment.SetPreviewOracle(next);
            Play(beepClip, 0.6f);
            UpdateOracleLabel();
            RefreshCircuit(animateBars: true);
        }

        private void UpdateOracleLabel()
        {
            if (oracleLabel == null) return;
            int f = experiment.PreviewOracle;
            string kind = OracleFunctions.IsBalanced(f) ? "zbalansowana" : "stała";
            oracleLabel.text = $"podgląd: {OracleFunctions.Describe(f)} <size=80%>({kind})</size>";
        }

        private void Start()
        {
            SetInteractable(false);
            UpdateHeader();
            legend.text = BuildLegend();
            lockText.text = BuildLockDescription();
            FitInside(lockText, lockText.fontSize, 12f);
            FitInside(oracleLabel, oracleLabel != null ? oracleLabel.fontSize : 18f, 10f);
            FitInside(stateText, stateText.fontSize, 12f);
            ConfigureResultsText();
            resultsText.text = "—";
            footer.text = string.Empty;
            SetBody($"<color={Hex(accent)}>{Def.code}</color>\n\n> Terminal w trybie czuwania_");
            UpdateOracleLabel();
            RefreshCircuit(animateBars: false);
            SetEditingEnabled(false);
        }

        // ───────────── Wywoływane przez FocusInteractable ─────────────

        public void OnFocusEntered()
        {
            _focused = true;
            SetInteractable(true);

            if (!_booted)
            {
                _booted = true;
                StartCoroutine(Boot());
            }
            else
            {
                SelectDefault();
            }
        }

        public void OnFocusExited()
        {
            _focused = false;
            SetInteractable(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        // ───────────── Edycja ─────────────

        private IEnumerator Boot()
        {
            Play(beepClip);
            yield return TypeRoutine($"<color={Hex(accent)}><b>{Def.code}: {Def.title}</b></color>\n{Def.bootMessage}\n\n{Def.intro}");
            footer.text = "[klik] bramka z palety → obwód    [klik] krok w obwodzie → usuń    [Esc] wyjdź";
            _busy = false;
            SetEditingEnabled(true);
            SelectDefault();
        }

        private void AddStep(PaletteItem item)
        {
            if (_busy || Circuit.Steps.Count >= MaxSteps) return;
            // Kroki gracza trafiają przed zablokowany koniec obwodu (np. H [ _ ] H).
            ExperimentDefinition.InsertStep(Circuit, Circuit.Steps.Count - _suffix, item.gate, item.target, item.control);
            experiment.NotifyCircuitChanged();
            Play(beepClip);
            RefreshCircuit(animateBars: true);
        }

        private void RemoveStep(int column)
        {
            if (_busy || IsLocked(column) || column >= Circuit.Steps.Count) return;
            Circuit.RemoveAt(column);
            experiment.NotifyCircuitChanged();
            Play(confirmClip, 0.6f);
            RefreshCircuit(animateBars: true);
        }

        private void ClearCircuit()
        {
            if (_busy || Circuit.Steps.Count <= _locked + _suffix) return;
            while (Circuit.Steps.Count > _locked + _suffix)
                Circuit.RemoveAt(Circuit.Steps.Count - _suffix - 1);
            experiment.NotifyCircuitChanged();
            Play(confirmClip, 0.6f);
            RefreshCircuit(animateBars: true);
        }

        private int MaxSteps => Mathf.Min(Def.maxGates, _columns);

        /// <summary>Krok zablokowany przez grę: przygotowany początek albo stały koniec obwodu.</summary>
        private bool IsLocked(int column)
        {
            int count = Circuit.Steps.Count;
            return column < _locked || (column >= count - _suffix && column < count);
        }

        // ───────────── Serie pomiarów ─────────────

        /// <summary>Tryb AllShotsMatch: kilka pomiarów, każdy musi dać wymagany wynik.</summary>
        private IEnumerator RunSeries()
        {
            if (!BeginRun()) yield break;

            int shots = experiment.ShotsRequired;
            double pRequired = experiment.RequiredResultProbability();
            var results = new List<int>(shots);
            resultsText.text = string.Empty;

            for (int i = 0; i < shots; i++)
            {
                Play(measureClip, 0.5f);
                // Migotanie – czysto wizualne; wynik daje rdzeń kwantowy (MeasureShot).
                for (float t = 0f; t < shotDuration; t += 0.06f)
                {
                    resultsText.text = FormatResults(results) + $"<color={Hex(dim)}>{(Random.value < 0.5f ? 0 : 1)}</color>";
                    yield return new WaitForSeconds(0.06f);
                }

                results.Add(experiment.MeasureShot());
                resultsText.text = FormatResults(results);
                Play(Def.IsSatisfiedBy(results[i]) ? beepClip : failClip, 0.6f);
                yield return new WaitForSeconds(0.25f);
            }

            MeasurementOutcome outcome = FinishRun(results);
            string resultsPlain = string.Join(" ", results);
            string p = Pct(pRequired);
            string series = Pct(System.Math.Pow(pRequired, shots));

            if (outcome.Success)
            {
                Succeed(string.Format(pRequired > 0.999 ? Def.runCertainText : Def.runLuckyText, resultsPlain, p, series));
                yield break;
            }

            Fail(string.Format(Def.runFailText, resultsPlain, p, series, shots, Def.requiredResult), showHint: true);
        }

        /// <summary>Tryb Distribution: szybka seria wielu pomiarów z histogramem na żywo.</summary>
        private IEnumerator RunDistribution()
        {
            if (!BeginRun()) yield break;

            int shots = experiment.ShotsRequired;
            double pOne = experiment.ProbabilityOfOne();
            var (min, max) = Def.AcceptedOnesRange();
            var results = new List<int>(shots);
            int ones = 0;

            Play(measureClip, 0.5f);
            float delay = distributionRunTime / shots;
            for (int i = 0; i < shots; i++)
            {
                int r = experiment.MeasureShot();
                results.Add(r);
                ones += r;
                resultsText.text = Histogram(ones, i + 1, shots, min, max);
                if (i % 5 == 0) Play(typeClip, 0.45f);
                yield return new WaitForSeconds(delay);
            }

            MeasurementOutcome outcome = FinishRun(results);
            double chance = Statistics.BinomialProbabilityInRange(shots, pOne, min, max);
            object[] args =
            {
                ones, shots, Pct((double)ones / shots),
                Pct(Def.targetOneFraction - Def.fractionTolerance), Pct(Def.targetOneFraction + Def.fractionTolerance),
                Pct(pOne), Pct(chance)
            };

            if (outcome.Success)
            {
                Succeed(string.Format(Def.distributionSuccessText, args));
                yield break;
            }

            bool circuitIsRight = System.Math.Abs(pOne - Def.targetOneFraction) <= Def.fractionTolerance + 1e-9;
            string message = string.Format(Def.distributionFailText, args) + "\n" +
                             (circuitIsRight
                                 ? $"<color={Hex(accent)}>{Def.fluctuationText}</color>"
                                 : string.Format(Def.adjustCircuitText, Pct(Def.targetOneFraction)));
            Fail(message, showHint: !circuitIsRight);
        }

        /// <summary>Tryb Correlated (2 kubity): pary wyników muszą być zgodne, a w serii muszą wystąpić 00 i 11.</summary>
        private IEnumerator RunCorrelated()
        {
            if (!BeginRun()) yield break;

            int shots = experiment.ShotsRequired;
            double[] p = experiment.OutcomeProbabilities();
            double pEqual = p.Length >= 4 ? p[0] + p[3] : 0;
            var results = new List<int>(shots);

            for (int i = 0; i < shots; i++)
            {
                Play(measureClip, 0.35f);
                for (float t = 0f; t < shotDuration * 0.6f; t += 0.06f)
                {
                    resultsText.text = FormatPairs(results) + $"<color={Hex(dim)}>{Random.Range(0, 2)}{Random.Range(0, 2)}</color>";
                    yield return new WaitForSeconds(0.06f);
                }

                int r = experiment.MeasureShot();
                results.Add(r);
                resultsText.text = FormatPairs(results);
                Play(r == 0 || r == 3 ? beepClip : failClip, 0.6f);
                yield return new WaitForSeconds(0.15f);
            }

            MeasurementOutcome outcome = FinishRun(results);
            string resultsPlain = string.Join(" ", results.ConvertAll(PairLabel));
            int mismatches = results.FindAll(r => r == 1 || r == 2).Count;
            object[] args = { resultsPlain, Pct(pEqual), Pct(CurrentEntanglement()), mismatches };

            if (outcome.Success)
            {
                Succeed(string.Format(Def.correlatedSuccessText, args));
                yield break;
            }

            string text = mismatches > 0 ? Def.correlatedMismatchText : Def.correlatedNoVarietyText;
            Fail(string.Format(text, args), showHint: true);
        }

        /// <summary>Tryb OracleClassification: każdy pomiar z losową, ukrytą funkcją f.</summary>
        private IEnumerator RunOracle()
        {
            if (!BeginRun()) yield break;

            int shots = experiment.ShotsRequired;
            double accuracy = experiment.OracleClassificationAccuracy();
            var results = new List<int>(shots);

            for (int i = 0; i < shots; i++)
            {
                Play(measureClip, 0.3f);
                for (float t = 0f; t < shotDuration * 0.5f; t += 0.06f)
                {
                    resultsText.text = FormatOracleResults(results, pending: true);
                    yield return new WaitForSeconds(0.06f);
                }

                int r = experiment.MeasureOracleShot();
                results.Add(r);
                resultsText.text = FormatOracleResults(results, pending: false);
                Play(ExperimentDefinition.IsOracleAnswerCorrect(r) ? beepClip : failClip, 0.6f);
                yield return new WaitForSeconds(0.12f);
            }

            MeasurementOutcome outcome = FinishRun(results);
            if (outcome.Success)
            {
                Succeed(string.Format(Def.oracleSuccessText, shots));
                yield break;
            }

            int wrong = results.FindAll(r => !ExperimentDefinition.IsOracleAnswerCorrect(r)).Count;
            Fail(string.Format(Def.oracleFailText, wrong, shots, Pct(accuracy)), showHint: true);
        }

        /// <summary>Wyniki orakulum w dwóch kolumnach: S/Z (stała/zbalansowana) → wynik q0 i ✓/✗.</summary>
        private string FormatOracleResults(List<int> results, bool pending)
        {
            int shots = experiment.ShotsRequired;
            int rows = (shots + 1) / 2;
            var entries = new string[shots];
            for (int i = 0; i < shots; i++)
            {
                if (i < results.Count)
                {
                    int r = results[i];
                    bool ok = ExperimentDefinition.IsOracleAnswerCorrect(r);
                    string kind = OracleFunctions.IsBalanced(r >> 1) ? "Z" : "S";
                    entries[i] = $"<color={Hex(ok ? accent : warning)}>{kind}→{r & 1} {(ok ? "✓" : "✗")}</color>";
                }
                else
                {
                    entries[i] = i == results.Count && pending
                        ? $"<color={Hex(dim)}>?→{Random.Range(0, 2)}  </color>"
                        : $"<color={Hex(dim)}>·      </color>";
                }
            }

            var sb = new StringBuilder();
            for (int row = 0; row < rows; row++)
            {
                sb.Append(entries[row]);
                if (row + rows < shots) sb.Append("    ").Append(entries[row + rows]);
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd();
        }

        private bool BeginRun()
        {
            if (_busy) return false;
            _busy = true;
            SetEditingEnabled(false);
            StopTyping();
            resultsText.text = string.Empty;
            SetBody($"<color={Hex(accent)}>> URUCHAMIANIE OBWODU: {Circuit}</color>\n> Seria pomiarów: {experiment.ShotsRequired}");
            return true;
        }

        private MeasurementOutcome FinishRun(List<int> results)
        {
            MeasurementOutcome outcome = experiment.CompleteRun(results);
            experiment.NotifyCircuitChanged(); // podgląd wraca do stanu przed pomiarem
            RefreshCircuit(animateBars: false);
            UpdateHeader();
            return outcome;
        }

        private void Succeed(string message)
        {
            Play(successClip);
            StartTyping(message);
            footer.text = $"<color={Hex(accent)}>ZAMEK ODBLOKOWANY</color>    [Esc] wyjdź";
            // Edycja pozostaje zablokowana – eksperyment rozwiązany.
        }

        private void Fail(string message, bool showHint)
        {
            _failures++;
            Play(failClip);
            if (showHint && Def.hintAfterFailures > 0 && _failures >= Def.hintAfterFailures && !string.IsNullOrEmpty(Def.hintText))
                message += $"\n<color={Hex(warning)}>{Def.hintText}</color>";
            StartTyping(message);

            _busy = false;
            SetEditingEnabled(true);
            SelectDefault();
        }

        // ───────────── Odświeżanie obwodu i podglądu ─────────────

        private void RefreshCircuit(bool animateBars)
        {
            var steps = Circuit.Steps;
            var history = Circuit.BranchHistory();

            for (int col = 0; col < _columns; col++)
            {
                bool filled = col < steps.Count;
                bool locked = IsLocked(col);
                GateStep step = filled ? steps[col] : default;

                for (int wire = 0; wire < _wires; wire++)
                {
                    int i = wire * _columns + col;
                    slotButtons[i].interactable = !_busy && !locked && filled;
                    slotLabels[i].text = CellText(filled, step, wire);
                    slotLabels[i].color = !filled || !step.Touches(wire) ? dim
                        : step.IsOracle ? oracleColor
                        : locked ? dim
                        : step.IsMeasurement ? warning : accent;
                }

                if (controlLines != null && col < controlLines.Length && controlLines[col] != null)
                    controlLines[col].SetActive(filled && step.IsTwoQubit);

                columnLabels[col].text = filled ? StepLabel(history[col + 1]) + (locked ? " ▪" : string.Empty) : string.Empty;
            }

            var final = history[history.Count - 1];
            stateText.text = DescribeBranches(final);
            if (entanglementText != null) entanglementText.text = DescribeEntanglement(final);

            var probabilities = new float[barFills.Length];
            foreach (var branch in final)
                for (int k = 0; k < probabilities.Length; k++)
                    probabilities[k] += (float)(branch.Probability * branch.State.Probability(k));

            if (_bars != null) StopCoroutine(_bars);
            if (animateBars && isActiveAndEnabled) _bars = StartCoroutine(AnimateBars(probabilities));
            else SetBars(probabilities);

            bool full = steps.Count >= MaxSteps;
            foreach (var b in paletteButtons) b.interactable = !_busy && !full;
            clearButton.interactable = !_busy && steps.Count > _locked + _suffix;
        }

        /// <summary>Zawartość komórki siatki: nazwa bramki, ● / ⊕ dla CX, pionowa kreska dla kubitu „w środku” CX.</summary>
        private static string CellText(bool filled, GateStep step, int wire)
        {
            if (!filled) return "·";
            if (step.IsOracle) return step.Touches(wire) ? (wire == step.Control ? "x" : "Uf") : string.Empty;
            if (step.IsControlled)
            {
                if (wire == step.Control) return "●";
                if (wire == step.Qubit) return "⊕";
                return string.Empty;
            }
            return step.Qubit == wire ? step.Name : string.Empty;
        }

        private void SetEditingEnabled(bool enabled)
        {
            bool full = Circuit.Steps.Count >= MaxSteps;
            foreach (var b in paletteButtons) b.interactable = enabled && !full;
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int col = i % _columns;
                slotButtons[i].interactable = enabled && !IsLocked(col) && col < Circuit.Steps.Count;
            }
            clearButton.interactable = enabled && Circuit.Steps.Count > _locked + _suffix;
            runButton.interactable = enabled;
            if (oracleButton != null) oracleButton.interactable = enabled;
            runLabel.text = $"[ URUCHOM × {experiment.ShotsRequired} ]";
        }

        /// <summary>Podpis pod krokiem: nazwa stanu, P(1) dla nieznanych stanów 1 kubitu, „mix” po pomiarze pośrednim.</summary>
        private string StepLabel(IReadOnlyList<CircuitBranch> branches)
        {
            if (branches.Count != 1) return "mix";
            StateVector s = branches[0].State;
            string name = DiracFormatter.ShortName(s);
            if (name != null) return name;
            if (s.QubitCount == 1) return "1:" + (s.ProbabilityOfOne(0) * 100).ToString("0", Inv) + "%";
            return s.QubitCount == 2 && s.Concurrence() > 1e-6 ? "spl." : "ψ";
        }

        /// <summary>
        /// Jedna gałąź = czysty stan (superpozycja). Kilka gałęzi = mieszanina: wynik pomiaru pośredniego
        /// jest już rozstrzygnięty, tylko nieznany – to zwykła klasyczna losowość, bez interferencji.
        /// </summary>
        private string DescribeBranches(IReadOnlyList<CircuitBranch> branches)
        {
            if (branches.Count == 1)
            {
                StateVector state = branches[0].State;
                string full = DiracFormatter.Format(state);
                string shortName = DiracFormatter.ShortName(state);
                return $"|ψ⟩ = {full}" +
                       (shortName != null && shortName != full ? $"  <color={Hex(dim)}>= {shortName}</color>" : string.Empty);
            }

            var sb = new StringBuilder("<color=" + Hex(warning) + ">mieszanina:</color> ");
            for (int i = 0; i < branches.Count; i++)
            {
                if (i > 0) sb.Append("  ·  ");
                string name = DiracFormatter.ShortName(branches[i].State) ?? DiracFormatter.Format(branches[i].State);
                sb.Append(Pct(branches[i].Probability)).Append("% ").Append(name);
            }
            sb.Append($"\n<size=60%><color={Hex(dim)}>pomiar w środku zniszczył superpozycję – brak interferencji</color></size>");
            return sb.ToString();
        }

        private string DescribeEntanglement(IReadOnlyList<CircuitBranch> branches)
        {
            if (_wires != 2) return string.Empty;
            if (branches.Count != 1) return $"<color={Hex(dim)}>SPLĄTANIE: — (mieszanina)</color>";
            double c = branches[0].State.Concurrence();
            string color = c > 0.99 ? Hex(accent) : c > 1e-6 ? Hex(warning) : Hex(dim);
            return $"<color={color}>SPLĄTANIE: {Pct(c)}%</color>";
        }

        private double CurrentEntanglement()
        {
            var final = Circuit.FinalBranches();
            return _wires == 2 && final.Count == 1 ? final[0].State.Concurrence() : 0.0;
        }

        // ───────────── Teksty pomocnicze ─────────────

        private string BuildLockDescription()
        {
            switch (Def.lockMode)
            {
                case LockMode.Distribution:
                    float low = (Def.targetOneFraction - Def.fractionTolerance) * 100f;
                    float high = (Def.targetOneFraction + Def.fractionTolerance) * 100f;
                    return $"ZAMEK: jedynki {low.ToString("0", Inv)}–{high.ToString("0", Inv)}%\n<size=80%>seria {experiment.ShotsRequired} pomiarów</size>";
                case LockMode.Correlated:
                    return $"ZAMEK: q0 = q1\n<size=80%>{experiment.ShotsRequired} pomiarów, 00 i 11</size>";
                case LockMode.OracleClassification:
                    return "ZAMEK: rozpoznaj f\n<size=80%>q0: 0 = stała, 1 = zbal.</size>";
                default:
                    return $"ZAMEK: wynik {Def.requiredResult} × {experiment.ShotsRequired}";
            }
        }

        private void ConfigureResultsText()
        {
            if (Def.lockMode == LockMode.Distribution)
            {
                // Histogram tekstowy: mniejsza czcionka, wyrównanie do lewej.
                resultsText.fontSize = 22;
                resultsText.alignment = TextAlignmentOptions.Left;
                resultsText.margin = new Vector4(14, 0, 14, 0);
                resultsText.textWrappingMode = TextWrappingModes.NoWrap;
            }
            else if (Def.lockMode == LockMode.Correlated)
            {
                resultsText.fontSize = 34;
                resultsText.textWrappingMode = TextWrappingModes.Normal;
            }
            else if (Def.lockMode == LockMode.OracleClassification)
            {
                resultsText.fontSize = 22;
                resultsText.alignment = TextAlignmentOptions.Center;
                resultsText.margin = new Vector4(10, 6, 10, 6);
                resultsText.lineSpacing = -8;
                resultsText.textWrappingMode = TextWrappingModes.NoWrap;
            }

            // Wyniki zawsze mieszczą się w ramce: gdy tekst jest dłuższy, czcionka się zmniejsza
            // (np. 8 skrzynek orakulum w dwóch kolumnach albo długa seria pomiarów).
            FitInside(resultsText, resultsText.fontSize, 10f);
        }

        /// <summary>Automatyczne zmniejszanie czcionki i ucinanie nadmiaru – tekst nie wyjdzie poza ekran terminala.</summary>
        private static void FitInside(TMP_Text text, float maxSize, float minSize)
        {
            if (text == null) return;
            text.enableAutoSizing = true;
            text.fontSizeMax = maxSize;
            text.fontSizeMin = Mathf.Min(minSize, maxSize);
            text.overflowMode = TextOverflowModes.Truncate;
        }

        private string BuildLegend()
        {
            var seen = new HashSet<GateType>();
            var sb = new StringBuilder();
            foreach (var item in _palette)
            {
                if (!seen.Add(item.gate)) continue;
                string desc = GateDescriptions.TryGetValue(item.gate, out var d) ? d : string.Empty;
                sb.Append($"<color={Hex(accent)}>{item.gate}</color> – {desc}\n");
            }
            if (Circuit.HasOracle)
                sb.Append($"<color={Hex(oracleColor)}>Uf</color> – {GateDescriptions[GateType.Uf]}\n");
            return sb.ToString().TrimEnd();
        }

        private void UpdateHeader() =>
            headerRight.text = $"KUBITY: {_wires}    SERIE: {experiment.Attempts}";

        private string FormatResults(List<int> results)
        {
            var sb = new StringBuilder();
            foreach (int r in results)
                sb.Append($"<color={Hex(Def.IsSatisfiedBy(r) ? accent : warning)}>{r}</color> ");
            return sb.ToString();
        }

        private string FormatPairs(List<int> results)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < results.Count; i++)
            {
                int r = results[i];
                sb.Append($"<color={Hex(r == 0 || r == 3 ? accent : warning)}>{PairLabel(r)}</color>");
                sb.Append(i % 3 == 2 ? "\n" : " ");
            }
            return sb.ToString();
        }

        /// <summary>Histogram z bloków: długość paska ∝ liczbie wyników, na zielono gdy jedynki w zakresie celu.</summary>
        private string Histogram(int ones, int done, int total, int min, int max)
        {
            int zeros = done - ones;
            string Bar(int count) =>
                new string('█', Mathf.RoundToInt((float)count / total * histogramWidth)).PadRight(histogramWidth, '░');

            bool inRange = ones >= min && ones <= max;
            string onesColor = done < total || inRange ? Hex(accent) : Hex(warning);
            return $"<color={Hex(dim)}>0</color> {Bar(zeros)} {zeros,3}\n" +
                   $"<color={onesColor}>1 {Bar(ones)} {ones,3}</color>\n" +
                   $"<size=80%><color={Hex(dim)}>{done}/{total}   cel: {min}–{max}</color></size>";
        }

        /// <summary>Wynik pomiaru 2 kubitów jako „q1 q0”, np. 3 → "11".</summary>
        private static string PairLabel(int r) => ((r >> 1) & 1).ToString() + (r & 1).ToString();

        private static string Pct(double x) => (x * 100).ToString("0.#", Inv);

        private void SelectDefault()
        {
            if (!_focused || EventSystem.current == null) return;
            GameObject target = null;
            foreach (var b in paletteButtons)
                if (b.gameObject.activeInHierarchy && b.interactable) { target = b.gameObject; break; }
            if (target == null && runButton.interactable) target = runButton.gameObject;
            EventSystem.current.SetSelectedGameObject(target);
        }

        private void SetInteractable(bool value)
        {
            canvasGroup.interactable = value;
            canvasGroup.blocksRaycasts = value;
        }

        // ───────────── Paski ─────────────

        private IEnumerator AnimateBars(float[] targets)
        {
            var from = new float[barFills.Length];
            for (int k = 0; k < from.Length; k++) from[k] = barFills[k].anchorMax.x;

            var current = new float[targets.Length];
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                for (int k = 0; k < current.Length; k++) current[k] = Mathf.Lerp(from[k], targets[k], s);
                SetBars(current);
                yield return null;
            }
            SetBars(targets);
            _bars = null;
        }

        private void SetBars(float[] probabilities)
        {
            for (int k = 0; k < barFills.Length; k++)
            {
                float p = Mathf.Clamp01(probabilities[k]);
                barFills[k].anchorMax = new Vector2(p, 1f);
                barPercents[k].text = (p * 100f).ToString("0.#", Inv) + "%";
            }
        }

        // ───────────── Tekst i dźwięk ─────────────

        private void SetBody(string text)
        {
            body.text = text;
            body.maxVisibleCharacters = int.MaxValue;
        }

        private void StartTyping(string text)
        {
            StopTyping();
            _typing = StartCoroutine(TypeRoutine(text));
        }

        private void StopTyping()
        {
            if (_typing != null) StopCoroutine(_typing);
            _typing = null;
            body.maxVisibleCharacters = int.MaxValue;
        }

        private IEnumerator TypeRoutine(string text)
        {
            body.text = text;
            body.maxVisibleCharacters = 0;
            body.ForceMeshUpdate();
            int total = body.textInfo.characterCount;
            int lastSound = 0;
            for (float shown = 0f; shown < total; shown += charsPerSecond * Time.deltaTime)
            {
                int visible = (int)shown;
                body.maxVisibleCharacters = visible;
                if (visible - lastSound >= 3) { lastSound = visible; Play(typeClip, 0.35f); }
                yield return null;
            }
            body.maxVisibleCharacters = int.MaxValue;
        }

        private void Play(AudioClip clip, float volume = 1f)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, volume);
        }

        private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
