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
    /// Terminal z edytorem obwodów: paleta bramek, oś czasu kubitu q0 z podglądem stanu po każdej bramce,
    /// prawdopodobieństwa przed pomiarem i seria pomiarów sprawdzana przez zamek.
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
        [SerializeField] private TMP_Text resultsText;
        [SerializeField] private TMP_Text lockText;
        [SerializeField] private TMP_Text legend;
        [SerializeField] private TMP_Text footer;

        [Header("Obwód")]
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private TMP_Text[] slotLabels;
        [SerializeField] private TMP_Text[] stepLabels;
        [SerializeField] private Button[] paletteButtons;
        [SerializeField] private TMP_Text[] paletteLabels;

        [Header("Prawdopodobieństwa")]
        [SerializeField] private RectTransform barFill0;
        [SerializeField] private RectTransform barFill1;
        [SerializeField] private TMP_Text barPercent0;
        [SerializeField] private TMP_Text barPercent1;

        [Header("Przyciski")]
        [SerializeField] private Button runButton;
        [SerializeField] private TMP_Text runLabel;
        [SerializeField] private Button clearButton;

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

        [Header("Kolory")]
        [SerializeField] private Color accent = new Color(0.45f, 1f, 0.65f);
        [SerializeField] private Color warning = new Color(1f, 0.7f, 0.25f);
        [SerializeField] private Color dim = new Color(0.25f, 0.55f, 0.38f);

        private static readonly Dictionary<GateType, string> GateDescriptions = new Dictionary<GateType, string>
        {
            { GateType.X, "zamienia |0⟩ ↔ |1⟩" },
            { GateType.H, "superpozycja: |0⟩ → |+⟩" },
            { GateType.Z, "odwraca fazę: |1⟩ → −|1⟩" },
            { GateType.I, "nic nie zmienia" },
            { GateType.M, "pomiar w środku obwodu" },
            { GateType.R, "obrót o 60°: z |0⟩ daje 25% jedynek" },
        };

        [Header("Tryb rozkładu")]
        [Tooltip("Łączny czas animacji serii w trybie Distribution (s).")]
        [SerializeField] private float distributionRunTime = 3f;
        [SerializeField] private int histogramWidth = 16;

        private GateType[] _palette;
        private int _locked;
        private int _suffix;
        private bool _booted;
        private bool _focused;
        private bool _busy = true;
        private int _failures;
        private Coroutine _typing;
        private Coroutine _bars;

        private ExperimentDefinition Def => experiment.Definition;
        private CultureInfo Inv => CultureInfo.InvariantCulture;

        private void Awake()
        {
            if (canvas != null && canvas.worldCamera == null) canvas.worldCamera = Camera.main;

            _palette = Def.allowedGates ?? new GateType[0];
            _locked = Def.LockedStepCount;
            _suffix = Def.LockedSuffixCount;
            for (int i = 0; i < paletteButtons.Length; i++)
            {
                bool used = i < _palette.Length;
                paletteButtons[i].gameObject.SetActive(used);
                if (!used) continue;

                GateType gate = _palette[i];
                paletteLabels[i].text = gate.ToString();
                paletteButtons[i].onClick.AddListener(() => AddGate(gate));
            }

            for (int i = 0; i < slotButtons.Length; i++)
            {
                int index = i;
                slotButtons[i].onClick.AddListener(() => RemoveGate(index));
                slotButtons[i].gameObject.SetActive(i < Def.maxGates);
            }

            runButton.onClick.AddListener(() =>
            {
                Play(confirmClip);
                StartCoroutine(Def.lockMode == LockMode.Distribution ? RunDistribution() : RunSeries());
            });
            clearButton.onClick.AddListener(ClearCircuit);
        }

        private void Start()
        {
            SetInteractable(false);
            UpdateHeader();
            legend.text = BuildLegend();
            if (Def.lockMode == LockMode.Distribution)
            {
                float low = (Def.targetOneFraction - Def.fractionTolerance) * 100f;
                float high = (Def.targetOneFraction + Def.fractionTolerance) * 100f;
                lockText.text = $"ZAMEK: jedynki {low.ToString("0", Inv)}–{high.ToString("0", Inv)}%\n<size=80%>seria {experiment.ShotsRequired} pomiarów</size>";
                // Histogram tekstowy: mniejsza czcionka, wyrównanie do lewej.
                resultsText.fontSize = 22;
                resultsText.alignment = TextAlignmentOptions.Left;
                resultsText.margin = new Vector4(14, 0, 14, 0);
                resultsText.textWrappingMode = TextWrappingModes.NoWrap;
            }
            else
            {
                lockText.text = $"ZAMEK: wynik {Def.requiredResult} × {experiment.ShotsRequired}";
            }
            resultsText.text = "—";
            footer.text = string.Empty;
            SetBody($"<color={Hex(accent)}>{Def.code}</color>\n\n> Terminal w trybie czuwania_");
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

        // ───────────── Przebieg ─────────────

        private IEnumerator Boot()
        {
            Play(beepClip);
            yield return TypeRoutine($"<color={Hex(accent)}><b>{Def.code}: {Def.title}</b></color>\n{Def.bootMessage}\n\n{Def.intro}");
            footer.text = "[klik] bramka z palety → obwód    [klik] bramka w obwodzie → usuń    [Esc] wyjdź";
            _busy = false;
            SetEditingEnabled(true);
            SelectDefault();
        }

        private void AddGate(GateType gate)
        {
            if (_busy || experiment.Circuit.Steps.Count >= Def.maxGates) return;
            // Bramki gracza trafiają przed zablokowany koniec obwodu (np. H [ _ ] H).
            ExperimentDefinition.InsertStep(experiment.Circuit, experiment.Circuit.Steps.Count - _suffix, gate, 0);
            experiment.NotifyCircuitChanged();
            Play(beepClip);
            RefreshCircuit(animateBars: true);
        }

        private void RemoveGate(int index)
        {
            if (_busy || IsLocked(index) || index >= experiment.Circuit.Steps.Count) return;
            experiment.Circuit.RemoveAt(index);
            experiment.NotifyCircuitChanged();
            Play(confirmClip, 0.6f);
            RefreshCircuit(animateBars: true);
        }

        private void ClearCircuit()
        {
            if (_busy || experiment.Circuit.Steps.Count <= _locked + _suffix) return;
            while (experiment.Circuit.Steps.Count > _locked + _suffix)
                experiment.Circuit.RemoveAt(experiment.Circuit.Steps.Count - _suffix - 1);
            experiment.NotifyCircuitChanged();
            Play(confirmClip, 0.6f);
            RefreshCircuit(animateBars: true);
        }

        private IEnumerator RunSeries()
        {
            if (_busy) yield break;
            _busy = true;
            SetEditingEnabled(false);
            StopTyping();

            int shots = experiment.ShotsRequired;
            double pRequired = experiment.RequiredResultProbability();
            var results = new List<int>(shots);
            resultsText.text = string.Empty;
            SetBody($"<color={Hex(accent)}>> URUCHAMIANIE OBWODU: {experiment.Circuit}</color>\n> Seria pomiarów: {shots}");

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
                Play(results[i] == Def.requiredResult ? beepClip : failClip, 0.6f);
                yield return new WaitForSeconds(0.25f);
            }

            MeasurementOutcome outcome = experiment.CompleteRun(results);
            experiment.NotifyCircuitChanged(); // podgląd wraca do stanu przed pomiarem
            RefreshCircuit(animateBars: false);
            UpdateHeader();

            string resultsPlain = string.Join(" ", results);
            string p = (pRequired * 100).ToString("0.#", Inv);
            string series = (System.Math.Pow(pRequired, shots) * 100).ToString("0.#", Inv);

            if (outcome.Success)
            {
                Play(successClip);
                string text = pRequired > 0.999 ? Def.runCertainText : Def.runLuckyText;
                StartTyping(string.Format(text, resultsPlain, p, series));
                footer.text = $"<color={Hex(accent)}>ZAMEK ODBLOKOWANY</color>    [Esc] wyjdź";
                yield break; // edycja pozostaje zablokowana
            }

            _failures++;
            Play(failClip);
            string message = string.Format(Def.runFailText, resultsPlain, p, series, shots, Def.requiredResult);
            if (Def.hintAfterFailures > 0 && _failures >= Def.hintAfterFailures && !string.IsNullOrEmpty(Def.hintText))
                message += $"\n<color={Hex(warning)}>{Def.hintText}</color>";
            StartTyping(message);

            _busy = false;
            SetEditingEnabled(true);
            SelectDefault();
        }

        /// <summary>Tryb rozkładu: szybka seria wielu pomiarów z histogramem na żywo.</summary>
        private IEnumerator RunDistribution()
        {
            if (_busy) yield break;
            _busy = true;
            SetEditingEnabled(false);
            StopTyping();

            int shots = experiment.ShotsRequired;
            double pOne = experiment.ProbabilityOfOne();
            var (min, max) = Def.AcceptedOnesRange();
            var results = new List<int>(shots);
            int ones = 0;

            SetBody($"<color={Hex(accent)}>> URUCHAMIANIE OBWODU: {experiment.Circuit}</color>\n> Seria pomiarów: {shots}");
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

            MeasurementOutcome outcome = experiment.CompleteRun(results);
            experiment.NotifyCircuitChanged();
            RefreshCircuit(animateBars: false);
            UpdateHeader();

            double fraction = (double)ones / shots;
            double chance = Statistics.BinomialProbabilityInRange(shots, pOne, min, max);
            object[] args =
            {
                ones, shots, Pct(fraction),
                Pct(Def.targetOneFraction - Def.fractionTolerance), Pct(Def.targetOneFraction + Def.fractionTolerance),
                Pct(pOne), Pct(chance)
            };

            if (outcome.Success)
            {
                Play(successClip);
                StartTyping(string.Format(Def.distributionSuccessText, args));
                footer.text = $"<color={Hex(accent)}>ZAMEK ODBLOKOWANY</color>    [Esc] wyjdź";
                yield break;
            }

            _failures++;
            Play(failClip);
            bool circuitIsRight = System.Math.Abs(pOne - Def.targetOneFraction) <= Def.fractionTolerance + 1e-9;
            string message = string.Format(Def.distributionFailText, args) + "\n" +
                             (circuitIsRight
                                 ? $"<color={Hex(accent)}>{Def.fluctuationText}</color>"
                                 : string.Format(Def.adjustCircuitText, Pct(Def.targetOneFraction)));
            if (!circuitIsRight && Def.hintAfterFailures > 0 && _failures >= Def.hintAfterFailures && !string.IsNullOrEmpty(Def.hintText))
                message += $"\n<color={Hex(warning)}>{Def.hintText}</color>";
            StartTyping(message);

            _busy = false;
            SetEditingEnabled(true);
            SelectDefault();
        }

        /// <summary>Histogram z bloków: długość paska ∝ liczbie wyników, na zielono gdy jedynki w zakresie celu.</summary>
        private string Histogram(int ones, int done, int total, int min, int max)
        {
            int zeros = done - ones;
            string Bar(int count) =>
                new string('█', Mathf.RoundToInt((float)count / total * histogramWidth)).PadRight(histogramWidth, '░');

            bool inRange = ones >= min && ones <= max;
            string onesColor = done < total ? Hex(accent) : inRange ? Hex(accent) : Hex(warning);
            return $"<color={Hex(dim)}>0</color> {Bar(zeros)} {zeros,3}\n" +
                   $"<color={onesColor}>1 {Bar(ones)} {ones,3}</color>\n" +
                   $"<size=80%><color={Hex(dim)}>{done}/{total}   cel: {min}–{max}</color></size>";
        }

        private string Pct(double x) => (x * 100).ToString("0.#", Inv);

        // ───────────── Odświeżanie ─────────────

        private void RefreshCircuit(bool animateBars)
        {
            var steps = experiment.Circuit.Steps;
            var history = experiment.Circuit.BranchHistory();

            for (int i = 0; i < slotButtons.Length; i++)
            {
                bool filled = i < steps.Count;
                bool locked = IsLocked(i);
                slotButtons[i].interactable = !_busy && !locked;
                slotLabels[i].text = filled ? steps[i].Name : "·";
                slotLabels[i].color = !filled || locked ? dim : steps[i].IsMeasurement ? warning : accent;
                stepLabels[i].text = filled ? StepLabel(history[i + 1]) : string.Empty;
                if (locked && filled) stepLabels[i].text += " ▪";
            }

            var final = history[history.Count - 1];
            stateText.text = DescribeBranches(final);

            double pOne = 0;
            foreach (var branch in final) pOne += branch.Probability * branch.State.ProbabilityOfOne(0);
            float p0 = (float)(1.0 - pOne);
            if (_bars != null) StopCoroutine(_bars);
            if (animateBars && isActiveAndEnabled) _bars = StartCoroutine(AnimateBars(p0));
            else SetBars(p0);

            bool full = steps.Count >= Def.maxGates;
            foreach (var b in paletteButtons) b.interactable = !_busy && !full;
            clearButton.interactable = !_busy && steps.Count > _locked + _suffix;
        }

        /// <summary>Krok zablokowany przez grę: przygotowany początek albo stały koniec obwodu (przesuwa się przy wstawianiu).</summary>
        private bool IsLocked(int index)
        {
            int count = experiment.Circuit.Steps.Count;
            return index < _locked || (index >= count - _suffix && index < count);
        }

        /// <summary>Podpis pod krokiem: nazwa stanu, a po pomiarze pośrednim – „mix” (mieszanina klasyczna).</summary>
        private string StepLabel(IReadOnlyList<CircuitBranch> branches)
        {
            if (branches.Count != 1) return "mix";
            StateVector s = branches[0].State;
            // Stan bez krótkiej nazwy (np. po obrocie R) – pokazujemy P(1).
            return DiracFormatter.ShortName(s) ?? "1:" + (s.ProbabilityOfOne(0) * 100).ToString("0", Inv) + "%";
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
                sb.Append((branches[i].Probability * 100).ToString("0.#", Inv)).Append("% ").Append(name);
            }
            sb.Append($"\n<size=60%><color={Hex(dim)}>pomiar w środku zniszczył superpozycję – brak interferencji</color></size>");
            return sb.ToString();
        }

        private void SetEditingEnabled(bool enabled)
        {
            foreach (var b in paletteButtons) b.interactable = enabled && experiment.Circuit.Steps.Count < Def.maxGates;
            for (int i = 0; i < slotButtons.Length; i++) slotButtons[i].interactable = enabled && !IsLocked(i);
            clearButton.interactable = enabled && experiment.Circuit.Steps.Count > _locked + _suffix;
            runButton.interactable = enabled;
            runLabel.text = $"[ URUCHOM × {experiment.ShotsRequired} ]";
        }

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

        private void UpdateHeader() =>
            headerRight.text = $"KUBITY: {Def.qubitCount}    SERIE: {experiment.Attempts}";

        private string BuildLegend()
        {
            var sb = new StringBuilder();
            foreach (var gate in _palette)
                sb.Append($"<color={Hex(accent)}>{gate}</color> – {GateDescriptions[gate]}\n");
            return sb.ToString().TrimEnd();
        }

        private string FormatResults(List<int> results)
        {
            var sb = new StringBuilder();
            foreach (int r in results)
                sb.Append($"<color={Hex(r == Def.requiredResult ? accent : warning)}>{r}</color> ");
            return sb.ToString();
        }

        // ───────────── Paski ─────────────

        private IEnumerator AnimateBars(float targetP0)
        {
            float from = barFill0.anchorMax.x;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                SetBars(Mathf.Lerp(from, targetP0, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            SetBars(targetP0);
            _bars = null;
        }

        private void SetBars(float p0)
        {
            p0 = Mathf.Clamp01(p0);
            barFill0.anchorMax = new Vector2(p0, 1f);
            barFill1.anchorMax = new Vector2(1f - p0, 1f);
            barPercent0.text = (p0 * 100f).ToString("0.#", Inv) + "%";
            barPercent1.text = ((1f - p0) * 100f).ToString("0.#", Inv) + "%";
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
