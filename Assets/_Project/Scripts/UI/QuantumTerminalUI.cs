using System;
using System.Collections;
using System.Globalization;
using QuantumRoom.Gameplay;
using QuantumRoom.Quantum;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Ekran komputera kwantowego (World Space Canvas na monitorze).
    ///
    /// Ekrany: Czuwanie → Start (komunikat eksperymentu) → Gotowość (stan + prawdopodobieństwa)
    /// → Pomiar (animacja) → Wynik (kolaps, wyjaśnienie) → [Ponów / Zmierz ponownie] albo Rozwiązane.
    /// </summary>
    public sealed class QuantumTerminalUI : MonoBehaviour
    {
        private enum Screen { Idle, Boot, Ready, Measuring, Result, Solved }

        [SerializeField] private ExperimentController experiment;
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Teksty")]
        [SerializeField] private TMP_Text headerRight;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text resultDigit;
        [SerializeField] private TMP_Text footer;

        [Header("Prawdopodobieństwa")]
        [SerializeField] private RectTransform barFill0;
        [SerializeField] private RectTransform barFill1;
        [SerializeField] private TMP_Text barPercent0;
        [SerializeField] private TMP_Text barPercent1;

        [Header("Przyciski")]
        [SerializeField] private Button primaryButton;
        [SerializeField] private TMP_Text primaryLabel;
        [SerializeField] private Button secondaryButton;
        [SerializeField] private TMP_Text secondaryLabel;

        [Header("Tempo")]
        [SerializeField] private float charsPerSecond = 80f;
        [SerializeField] private float measureDuration = 1.6f;
        [SerializeField] private float barAnimationTime = 0.5f;

        [Header("Dźwięk")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip typeClip;
        [SerializeField] private AudioClip beepClip;
        [SerializeField] private AudioClip confirmClip;
        [SerializeField] private AudioClip measureClip;
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip failClip;
        [Tooltip("Co ile znaków odtwarzać tyknięcie pisania.")]
        [SerializeField] private int typeSoundEvery = 3;

        [Header("Kolory")]
        [SerializeField] private Color accent = new Color(0.45f, 1f, 0.65f);
        [SerializeField] private Color warning = new Color(1f, 0.7f, 0.25f);
        [SerializeField] private Color dim = new Color(0.25f, 0.55f, 0.38f);

        private Screen _screen = Screen.Idle;
        private bool _booted;
        private bool _focused;
        private Coroutine _flow;
        private Coroutine _typing;
        private Coroutine _bars;
        private float _p0 = 1f;
        private Action _primaryAction;
        private Action _secondaryAction;

        private ExperimentDefinition Def => experiment.Definition;

        /// <summary>Terminal jest w trakcie animacji startu lub pomiaru (np. do blokowania dźwięków/wyjścia).</summary>
        public bool IsBusy => _screen == Screen.Boot || _screen == Screen.Measuring;

        private void Awake()
        {
            if (canvas != null && canvas.worldCamera == null) canvas.worldCamera = Camera.main;
            primaryButton.onClick.AddListener(() => { Play(confirmClip); _primaryAction?.Invoke(); });
            secondaryButton.onClick.AddListener(() => { Play(confirmClip); _secondaryAction?.Invoke(); });
        }

        private void Start()
        {
            SetInteractable(false);
            ShowIdle();
        }

        // ───────────── Wywoływane przez FocusInteractable (UnityEvent) ─────────────

        public void OnFocusEntered()
        {
            _focused = true;
            SetInteractable(true);

            if (!_booted)
            {
                _booted = true;
                Run(BootSequence());
            }
            else
            {
                SelectDefaultButton();
            }
        }

        public void OnFocusExited()
        {
            _focused = false;
            SetInteractable(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        // ───────────── Ekrany ─────────────

        private void ShowIdle()
        {
            _screen = Screen.Idle;
            UpdateHeader();
            HideButtons();
            resultDigit.text = string.Empty;
            stateText.text = string.Empty;
            SetBarsImmediate(experiment.State);
            SetBody($"<color={Hex(accent)}>{Def.code}</color>\n\n> Terminal w trybie czuwania_\n> Oczekiwanie na operatora.");
            footer.text = string.Empty;
        }

        private IEnumerator BootSequence()
        {
            _screen = Screen.Boot;
            HideButtons();
            footer.text = string.Empty;
            stateText.text = string.Empty;
            Play(beepClip);

            yield return TypeRoutine($"<color={Hex(accent)}><b>{Def.code}: {Def.title}</b></color>\n{Def.bootMessage}");
            yield return new WaitForSeconds(0.6f);
            yield return TypeRoutine($"<color={Hex(accent)}><b>{Def.code}: {Def.title}</b></color>\n{Def.bootMessage}\n\n{Def.intro}", keepTypedPrefix: true);

            ShowReady(null);
        }

        private void ShowReady(string message)
        {
            _screen = Screen.Ready;
            UpdateHeader();
            resultDigit.text = string.Empty;
            stateText.text = $"{Def.stateSymbol}\n<size=50%><color={Hex(dim)}>amplitudy: {DiracFormatter.Format(experiment.State)}</color></size>";
            AnimateBars(experiment.State);
            if (message != null) StartTyping(message);

            footer.text = "[Enter] potwierdź    [Esc] wyjdź";
            ShowButtons("[ WYKONAJ POMIAR ]", StartMeasurement);
        }

        private void StartMeasurement() => Run(MeasureSequence());

        private IEnumerator MeasureSequence()
        {
            _screen = Screen.Measuring;
            HideButtons();
            StopTyping();
            SetBody($"<color={Hex(accent)}>> POMIAR W TOKU…</color>\n> Odczyt stanu kubitu q0");
            footer.text = string.Empty;
            resultDigit.color = dim;
            Play(measureClip);

            // Szum na ekranie jest czysto wizualny – właściwy wynik daje rdzeń kwantowy poniżej.
            float elapsed = 0f;
            while (elapsed < measureDuration)
            {
                resultDigit.text = UnityEngine.Random.value < 0.5f ? "0" : "1";
                float jitter = Mathf.Clamp01(_p0 + UnityEngine.Random.Range(-0.15f, 0.15f));
                SetBar(barFill0, barPercent0, jitter, showPercent: false);
                SetBar(barFill1, barPercent1, 1f - jitter, showPercent: false);

                float step = Mathf.Lerp(0.04f, 0.14f, elapsed / measureDuration);
                elapsed += step;
                yield return new WaitForSeconds(step);
            }

            ShowResult(experiment.Measure());
        }

        private void ShowResult(MeasurementOutcome outcome)
        {
            UpdateHeader();
            Play(outcome.Success ? successClip : failClip);
            resultDigit.text = outcome.Result.ToString(CultureInfo.InvariantCulture);
            resultDigit.color = outcome.Success ? accent : warning;
            stateText.text = $"|ψ⟩ = {DiracFormatter.Format(experiment.State)}\n<size=50%><color={Hex(dim)}>" +
                             (outcome.WasSuperposition ? "superpozycja zniszczona pomiarem" : "stan bez zmian – był już skolapsowany") +
                             "</color></size>";
            AnimateBars(experiment.State);

            string message;
            if (outcome.Success)
                message = string.Format(Def.successText, outcome.Result, Def.requiredResult);
            else if (!outcome.WasSuperposition)
                message = string.Format(Def.repeatMeasurementText, outcome.Result, Def.requiredResult);
            else
                message = string.Format(Def.failureText, outcome.Result, Def.requiredResult);
            StartTyping(message);

            if (outcome.Success)
            {
                _screen = Screen.Solved;
                HideButtons();
                footer.text = $"<color={Hex(accent)}>ZAMEK ODBLOKOWANY</color>    [Esc] wyjdź";
            }
            else
            {
                _screen = Screen.Result;
                footer.text = "[←/→] wybór    [Enter] potwierdź    [Esc] wyjdź";
                ShowButtons("[ PRZYGOTUJ UKŁAD PONOWNIE ]", PrepareAgain, "[ ZMIERZ PONOWNIE ]", StartMeasurement);
            }
        }

        private void PrepareAgain()
        {
            experiment.PrepareSystem();
            ShowReady(Def.preparedAgainText);
        }

        // ───────────── Przyciski ─────────────

        private void ShowButtons(string primaryText, Action primary, string secondaryText = null, Action secondary = null)
        {
            _primaryAction = primary;
            primaryLabel.text = primaryText;
            primaryButton.gameObject.SetActive(true);

            _secondaryAction = secondary;
            bool hasSecondary = secondary != null;
            secondaryButton.gameObject.SetActive(hasSecondary);
            if (hasSecondary) secondaryLabel.text = secondaryText;

            SelectDefaultButton();
        }

        private void HideButtons()
        {
            _primaryAction = null;
            _secondaryAction = null;
            primaryButton.gameObject.SetActive(false);
            secondaryButton.gameObject.SetActive(false);
        }

        private void SelectDefaultButton()
        {
            if (!_focused || EventSystem.current == null) return;
            GameObject target = primaryButton.gameObject.activeInHierarchy ? primaryButton.gameObject : null;
            EventSystem.current.SetSelectedGameObject(target);
        }

        private void SetInteractable(bool value)
        {
            canvasGroup.interactable = value;
            canvasGroup.blocksRaycasts = value;
        }

        // ───────────── Tekst ─────────────

        private void UpdateHeader() =>
            headerRight.text = $"KUBITY: {Def.qubitCount}    POMIARY: {experiment.Attempts}";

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

        private IEnumerator TypeRoutine(string text, bool keepTypedPrefix = false)
        {
            int start = keepTypedPrefix ? body.textInfo.characterCount : 0;
            body.text = text;
            body.maxVisibleCharacters = start;
            body.ForceMeshUpdate();
            int total = body.textInfo.characterCount;

            float shown = start;
            int lastSoundAt = start;
            while (shown < total)
            {
                shown += charsPerSecond * Time.deltaTime;
                int visible = Mathf.Min((int)shown, total);
                body.maxVisibleCharacters = visible;
                if (visible - lastSoundAt >= typeSoundEvery)
                {
                    lastSoundAt = visible;
                    Play(typeClip, 0.35f);
                }
                yield return null;
            }
            body.maxVisibleCharacters = int.MaxValue;
        }

        private void Play(AudioClip clip, float volume = 1f)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, volume);
        }

        // ───────────── Paski prawdopodobieństwa ─────────────

        private void AnimateBars(StateVector state)
        {
            if (_bars != null) StopCoroutine(_bars);
            _bars = StartCoroutine(AnimateBarsRoutine(1.0 - state.ProbabilityOfOne(0)));
        }

        private IEnumerator AnimateBarsRoutine(double target)
        {
            float from = barFill0.anchorMax.x;
            float to = (float)target;
            for (float t = 0f; t < 1f; t += Time.deltaTime / barAnimationTime)
            {
                float p = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                SetBar(barFill0, barPercent0, p, true);
                SetBar(barFill1, barPercent1, 1f - p, true);
                yield return null;
            }
            _p0 = to;
            SetBar(barFill0, barPercent0, to, true);
            SetBar(barFill1, barPercent1, 1f - to, true);
            _bars = null;
        }

        private void SetBarsImmediate(StateVector state)
        {
            _p0 = (float)(1.0 - state.ProbabilityOfOne(0));
            SetBar(barFill0, barPercent0, _p0, true);
            SetBar(barFill1, barPercent1, 1f - _p0, true);
        }

        private static void SetBar(RectTransform fill, TMP_Text label, float p, bool showPercent)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
            label.text = showPercent ? (p * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%" : "…";
        }

        private void Run(IEnumerator routine)
        {
            if (_flow != null) StopCoroutine(_flow);
            _flow = StartCoroutine(routine);
        }

        private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
