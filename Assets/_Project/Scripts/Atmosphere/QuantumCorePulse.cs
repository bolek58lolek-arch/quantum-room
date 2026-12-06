using QuantumRoom.Gameplay;
using UnityEngine;

namespace QuantumRoom.Atmosphere
{
    /// <summary>
    /// Serce komputera kwantowego: procesor i jego światło pulsują powoli, a każdy pomiar
    /// wywołuje błysk (złoty – zamek otwarty, czerwony – wynik błędny).
    /// </summary>
    public sealed class QuantumCorePulse : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private ExperimentController experiment;
        [SerializeField] private Light coreLight;
        [SerializeField] private Renderer[] glowRenderers;
        [SerializeField] private Color idleColor = new Color(0.65f, 0.4f, 1f);
        [SerializeField] private Color successColor = new Color(1f, 0.8f, 0.35f);
        [SerializeField] private Color failColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField] private float emission = 3f;
        [SerializeField] private float pulseSpeed = 1.3f;

        private float _baseIntensity;
        private float _flash;
        private Color _flashColor;
        private MaterialPropertyBlock _block;

        private void Awake() => _baseIntensity = coreLight != null ? coreLight.intensity : 1f;

        private void OnEnable()
        {
            if (experiment != null) experiment.Measured += OnMeasured;
        }

        private void OnDisable()
        {
            if (experiment != null) experiment.Measured -= OnMeasured;
        }

        private void OnMeasured(MeasurementOutcome outcome)
        {
            _flash = 1f;
            _flashColor = outcome.Success ? successColor : failColor;
        }

        private void Update()
        {
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 0.6f);
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f * 0.5f);
            var color = Color.Lerp(idleColor, _flashColor, _flash);
            float level = pulse + _flash * 2.5f;

            if (coreLight != null)
            {
                coreLight.color = color;
                coreLight.intensity = _baseIntensity * level;
            }

            _block ??= new MaterialPropertyBlock();
            foreach (var r in glowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(EmissionColorId, color * (emission * level));
                r.SetPropertyBlock(_block);
            }
        }
    }
}
