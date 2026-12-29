using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using QuantumRoom.Quantum;
using TMPro;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>
    /// Fizyczne stanowisko eksperymentu – alternatywa dla komputera. Gracz bierze kafelki bramek z regału [E],
    /// kładzie je na torze obwodu, a przyciskiem POMIAR uruchamia serię. Sfera Blocha pokazuje stan na żywo.
    /// Fizyka ta sama co w terminalu: obwód w <see cref="ExperimentController"/>, ocena serii przez CompleteRun.
    /// Obsługuje tryb zamka AllShotsMatch (1 kubit).
    /// </summary>
    public sealed class TileStation : MonoBehaviour
    {
        [SerializeField] private ExperimentController experiment;
        [SerializeField] private TileSlot[] slots;
        [SerializeField] private TileDispenser[] dispensers;
        [SerializeField] private BlochSphereView bloch;
        [Tooltip("Zagadka, którą trzeba rozwiązać przed pomiarem; puste = pomiar od razu dostępny.")]
        [SerializeField] private MatrixPuzzle prerequisite;

        [Header("Wyświetlacz")]
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text resultsText;

        [Header("Dźwięk")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pickClip;
        [SerializeField] private AudioClip placeClip;
        [SerializeField] private AudioClip deniedClip;
        [SerializeField] private AudioClip measureClip;
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip failClip;

        [Header("Wygląd")]
        [SerializeField] private float shotDuration = 0.9f;
        [SerializeField] private Color accent = new Color(0.45f, 1f, 0.65f);
        [SerializeField] private Color warning = new Color(1f, 0.7f, 0.25f);
        [SerializeField] private Color dim = new Color(0.25f, 0.55f, 0.38f);
        [SerializeField] private Vector3 heldOffset = new Vector3(0.2f, -0.17f, 0.42f);

        private PaletteItem[] _palette;
        private int _locked, _suffix, _failures;
        private bool _busy;
        private int _held = -1;
        private GameObject _heldVisual;

        private ExperimentDefinition Def => experiment.Definition;
        private Circuit Circuit => experiment.Circuit;
        private int MaxSteps => Mathf.Min(Def.maxGates, slots.Length);
        private static CultureInfo Inv => CultureInfo.InvariantCulture;

        public int ShotsRequired => experiment.ShotsRequired;
        public bool CanRun => !_busy && !experiment.IsSolved;
        /// <summary>Pomiar czeka na rozwiązanie zagadki na tablicy.</summary>
        public bool IsLockedByPuzzle => prerequisite != null && !prerequisite.IsSolved;
        public bool CanUseDispensers => !_busy && !experiment.IsSolved;

        private void OnEnable()
        {
            if (prerequisite != null) prerequisite.Solved += ShowInstructions;
        }

        private void OnDisable()
        {
            if (prerequisite != null) prerequisite.Solved -= ShowInstructions;
        }

        private void Start()
        {
            _palette = Def.GetPalette();
            _locked = Def.LockedStepCount;
            _suffix = Def.LockedSuffixCount;

            if (header != null) header.text = $"{Def.code}  ·  {Def.title}";
            resultsText.text = "—";
            ShowInstructions();
            Refresh();
        }

        private void ShowInstructions()
        {
            string message = "Weź kafelek z regału <color=#FFFFFF>[E]</color>, połóż go na torze obwodu,\n" +
                             $"a potem wciśnij <color=#FF6A50>POMIAR</color>. Zamek: wynik {Def.requiredResult} × {ShotsRequired}.";
            if (IsLockedByPuzzle)
                message += $"\n<color={Hex(warning)}>POMIAR ZABLOKOWANY: najpierw rozwiąż zadania na tablicy {prerequisite.BoardTitle}.</color>";
            SetMessage(message);
        }

        // ───────────── Kafelki ─────────────

        public string DispenserPrompt(int paletteIndex)
        {
            string name = GateLabel(paletteIndex);
            return _held == paletteIndex ? $"Odłóż kafelek {name}" : $"Weź kafelek {name}";
        }

        public void Pick(TileDispenser dispenser)
        {
            if (!CanUseDispensers) return;
            int index = dispenser.PaletteIndex;
            ClearHeld();
            if (_held == index)
            {
                _held = -1;
                Play(placeClip, 0.5f);
                return;
            }

            _held = index;
            Play(pickClip);
            var cam = Camera.main;
            if (cam != null && dispenser.TileVisual != null)
            {
                _heldVisual = Instantiate(dispenser.TileVisual, cam.transform);
                foreach (var c in _heldVisual.GetComponentsInChildren<Collider>()) Destroy(c);
                _heldVisual.transform.localPosition = heldOffset;
                _heldVisual.transform.localRotation = Quaternion.Euler(-60f, 10f, 0f);
                _heldVisual.transform.localScale = dispenser.TileVisual.transform.lossyScale * 0.8f;
            }
        }

        private void ClearHeld()
        {
            if (_heldVisual != null) Destroy(_heldVisual);
            _heldVisual = null;
        }

        public bool CanUseSlot(int index) => !_busy && !experiment.IsSolved && index < slots.Length;

        public string SlotPrompt(int index)
        {
            int count = Circuit.Steps.Count;
            if (index < count)
                return IsLocked(index) ? $"Krok {StepLabel(Circuit.Steps[index])} zablokowany przez system" : $"Zdejmij kafelek {StepLabel(Circuit.Steps[index])}";
            if (_held < 0) return "Pusty slot – weź kafelek z regału";
            if (count >= MaxSteps) return "Tor obwodu pełny";
            return $"Połóż kafelek {GateLabel(_held)}";
        }

        public void UseSlot(int index)
        {
            if (!CanUseSlot(index)) return;
            int count = Circuit.Steps.Count;

            if (index < count)
            {
                if (IsLocked(index)) { Play(deniedClip, 0.6f); return; }
                Circuit.RemoveAt(index);
                experiment.NotifyCircuitChanged();
                Play(placeClip, 0.6f);
                Refresh();
                return;
            }

            if (_held < 0 || count >= MaxSteps) { Play(deniedClip, 0.6f); return; }

            var item = _palette[_held];
            // Kafelki gracza trafiają przed zablokowany koniec obwodu (np. H [ _ ] H).
            ExperimentDefinition.InsertStep(Circuit, count - _suffix, item.gate, item.target, item.control);
            experiment.NotifyCircuitChanged();
            _held = -1;
            ClearHeld();
            Play(placeClip);
            Refresh();
        }

        private bool IsLocked(int column)
        {
            int count = Circuit.Steps.Count;
            return column < _locked || (column >= count - _suffix && column < count);
        }

        // ───────────── Pomiar ─────────────

        public void Run()
        {
            if (!CanRun) return;
            if (IsLockedByPuzzle)
            {
                Play(deniedClip, 0.6f);
                ShowInstructions();
                return;
            }
            StartCoroutine(RunSeries());
        }

        private IEnumerator RunSeries()
        {
            _busy = true;
            int shots = ShotsRequired;
            double pRequired = experiment.RequiredResultProbability();
            var results = new List<int>(shots);
            resultsText.text = string.Empty;
            SetMessage($"<color={Hex(accent)}>> SERIA POMIARÓW: {shots}</color>");

            for (int i = 0; i < shots; i++)
            {
                Play(measureClip, 0.5f);
                bloch?.StartFlicker();
                for (float t = 0f; t < shotDuration; t += 0.07f)
                {
                    resultsText.text = FormatResults(results) + $"<color={Hex(dim)}>{(Random.value < 0.5f ? 0 : 1)}</color>";
                    yield return new WaitForSeconds(0.07f);
                }

                int r = experiment.MeasureShot();
                results.Add(r);
                bloch?.ShowCollapse(r);
                resultsText.text = FormatResults(results);
                yield return new WaitForSeconds(0.55f);
            }

            MeasurementOutcome outcome = experiment.CompleteRun(results);
            experiment.NotifyCircuitChanged(); // podgląd wraca do stanu przed pomiarem
            string plain = string.Join(" ", results);
            string p = Pct(pRequired);
            string series = Pct(System.Math.Pow(pRequired, shots));

            if (outcome.Success)
            {
                Play(successClip);
                SetMessage(string.Format(pRequired > 0.999 ? Def.runCertainText : Def.runLuckyText, plain, p, series)
                           + $"\n<color={Hex(accent)}>ZAMEK ODBLOKOWANY</color>");
                _held = -1;
                ClearHeld();
            }
            else
            {
                _failures++;
                Play(failClip);
                string message = string.Format(Def.runFailText, plain, p, series, shots, Def.requiredResult);
                if (Def.hintAfterFailures > 0 && _failures >= Def.hintAfterFailures && !string.IsNullOrEmpty(Def.hintText))
                    message += $"\n<color={Hex(warning)}>{Def.hintText}</color>";
                SetMessage(message);
            }

            yield return new WaitForSeconds(1.2f);
            _busy = false;
            Refresh();
        }

        // ───────────── Odświeżanie ─────────────

        private void Refresh()
        {
            var steps = Circuit.Steps;
            for (int i = 0; i < slots.Length; i++)
            {
                if (i < steps.Count) slots[i].Show(StepLabel(steps[i]), GateColor(steps[i].Name), IsLocked(i));
                else slots[i].Hide();
            }

            UpdateBloch();

            double[] probs = experiment.OutcomeProbabilities();
            double p0 = probs.Length > 0 ? probs[0] : 0, p1 = probs.Length > 1 ? probs[1] : 0;
            string formula = Circuit.HasMeasurements
                ? "<color=#FFB347>mieszanina – pomiar w środku obwodu zniszczył superpozycję</color>"
                : $"|ψ⟩ = {DiracFormatter.Format(Circuit.Prepare())}";
            if (stateText != null)
                stateText.text = $"{StartStateLine()}\n" +
                                 $"<color={Hex(dim)}>PO OBWODZIE:</color> {formula}\n" +
                                 $"P(0) {Bar(p0)} {Pct(p0),5}%\nP(1) {Bar(p1)} {Pct(p1),5}%";
        }

        /// <summary>
        /// „STAN POCZĄTKOWY: |0⟩” – od czego startuje kubit. Gdy system wstawił na początku zablokowane bramki
        /// (np. H w komorze 03), dopisujemy też stan po nich, bo od niego zaczyna się praca gracza.
        /// </summary>
        private string StartStateLine()
        {
            var history = Circuit.BranchHistory();
            string line = $"<color={Hex(dim)}>STAN POCZĄTKOWY:</color> {DiracFormatter.Format(history[0][0].State)}";

            if (_locked > 0 && history.Count > _locked && history[_locked].Count == 1)
            {
                var afterSystem = history[_locked][0].State;
                string name = DiracFormatter.ShortName(afterSystem) ?? DiracFormatter.Format(afterSystem);
                var gates = new List<string>();
                for (int i = 0; i < _locked && i < Circuit.Steps.Count; i++) gates.Add(Circuit.Steps[i].Name);
                line += $"   <color={Hex(dim)}>system: {string.Join(" → ", gates)} → </color>{name}";
            }
            return line;
        }

        /// <summary>Wektor Blocha końcowego stanu: średnia ważona po gałęziach (pomiary pośrednie → stan mieszany).</summary>
        private void UpdateBloch()
        {
            if (bloch == null) return;
            var history = Circuit.BranchHistory();
            var branches = history[history.Count - 1];
            double x = 0, y = 0, z = 0;
            foreach (var branch in branches)
            {
                System.Numerics.Complex a = branch.State.GetAmplitude(0);
                System.Numerics.Complex b = branch.State.GetAmplitude(1);
                System.Numerics.Complex ab = System.Numerics.Complex.Conjugate(a) * b;
                x += branch.Probability * 2 * ab.Real;
                y += branch.Probability * 2 * ab.Imaginary;
                z += branch.Probability * (a.Magnitude * a.Magnitude - b.Magnitude * b.Magnitude);
            }
            bloch.SetBloch(x, y, z);
        }

        // ───────────── Pomocnicze ─────────────

        private string GateLabel(int paletteIndex) =>
            _palette != null && paletteIndex >= 0 && paletteIndex < _palette.Length ? _palette[paletteIndex].Label(false) : "?";

        private static string StepLabel(GateStep step) => step.Name;

        public static Color GateColor(string name)
        {
            switch (name)
            {
                case "X": return new Color(1f, 0.35f, 0.3f);
                case "H": return new Color(0.35f, 0.7f, 1f);
                case "Z": return new Color(0.75f, 0.45f, 1f);
                case "M": return new Color(1f, 0.85f, 0.3f);
                default: return new Color(0.45f, 1f, 0.65f);
            }
        }

        private string FormatResults(List<int> results)
        {
            var sb = new StringBuilder();
            foreach (int r in results)
                sb.Append($"<color={Hex(Def.IsSatisfiedBy(r) ? accent : warning)}>{r}</color> ");
            return sb.ToString();
        }

        private void SetMessage(string text)
        {
            if (messageText != null) messageText.text = text;
        }

        private static string Bar(double p)
        {
            int n = Mathf.RoundToInt((float)p * 12f);
            return new string('█', n) + new string('░', 12 - n);
        }

        private void Play(AudioClip clip, float volume = 1f)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, volume);
        }

        private static string Pct(double x) => (x * 100).ToString("0.#", Inv);
        private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
