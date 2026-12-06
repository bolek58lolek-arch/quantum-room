using System.Collections;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>
    /// Drzwi sterowane wynikiem eksperymentu. Wynik spełniający warunek → odblokowanie i otwarcie
    /// (panel wsuwa się w ścianę). Inny wynik → lampka mruga na pomarańczowo.
    /// </summary>
    public sealed class DoorController : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private ExperimentController experiment;
        [SerializeField] private Transform doorPanel;
        [SerializeField] private SimpleInteractable interactable;

        [Header("Otwieranie")]
        [SerializeField] private Vector3 openOffset = new Vector3(1.1f, 0f, 0f);
        [SerializeField] private float unlockDelay = 0.6f;
        [SerializeField] private float openDuration = 1.6f;

        [Header("Lampka statusu")]
        [SerializeField] private Renderer statusLamp;
        [SerializeField] private Light statusLight;
        [SerializeField] private float lampIntensity = 2f;
        [SerializeField] private Color lockedColor = new Color(1f, 0.1f, 0.05f);
        [SerializeField] private Color deniedColor = new Color(1f, 0.55f, 0.05f);
        [SerializeField] private Color openColor = new Color(0.2f, 1f, 0.35f);

        [Header("Dźwięk")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip unlockClip;
        [SerializeField] private AudioClip slideClip;
        [SerializeField] private AudioClip deniedClip;

        private MaterialPropertyBlock _block;
        private Coroutine _feedback;

        public bool IsOpen { get; private set; }

        private void OnEnable()
        {
            if (experiment != null) experiment.Measured += OnMeasured;
        }

        private void OnDisable()
        {
            if (experiment != null) experiment.Measured -= OnMeasured;
        }

        private void Start() => SetLamp(lockedColor);

        private void OnMeasured(MeasurementOutcome outcome)
        {
            if (IsOpen) return;

            if (_feedback != null) StopCoroutine(_feedback);
            _feedback = StartCoroutine(outcome.Success ? OpenSequence() : DeniedSequence());
        }

        private IEnumerator OpenSequence()
        {
            IsOpen = true;
            if (interactable != null) interactable.CanInteract = false;
            SetLamp(openColor);
            Play(unlockClip);

            // Wszystkie świetlówki w pokoju migają na zielono – sygnał „zamek otwarty”.
            foreach (var flicker in FindObjectsByType<Atmosphere.LightFlicker>(FindObjectsSortMode.None))
                flicker.FlashColor(openColor);

            yield return new WaitForSeconds(unlockDelay);
            Play(slideClip);

            Vector3 closed = doorPanel.localPosition;
            Vector3 open = closed + openOffset;
            for (float t = 0f; t < 1f; t += Time.deltaTime / openDuration)
            {
                doorPanel.localPosition = Vector3.Lerp(closed, open, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            doorPanel.localPosition = open;
            _feedback = null;
        }

        private void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        }

        private IEnumerator DeniedSequence()
        {
            Play(deniedClip);
            for (int i = 0; i < 3; i++)
            {
                SetLamp(deniedColor);
                yield return new WaitForSeconds(0.15f);
                SetLamp(Color.black);
                yield return new WaitForSeconds(0.12f);
            }
            SetLamp(lockedColor);
            _feedback = null;
        }

        private void SetLamp(Color color)
        {
            if (statusLamp != null)
            {
                _block ??= new MaterialPropertyBlock();
                statusLamp.GetPropertyBlock(_block);
                _block.SetColor(EmissionColorId, color * lampIntensity);
                statusLamp.SetPropertyBlock(_block);
            }

            if (statusLight != null)
            {
                statusLight.color = color;
                statusLight.enabled = color.maxColorComponent > 0.01f;
            }
        }
    }
}
