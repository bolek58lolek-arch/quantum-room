using System.Collections;
using UnityEngine;

namespace QuantumRoom.Atmosphere
{
    /// <summary>
    /// Świetlówka: delikatne drganie jasności, co jakiś czas seria mignięć,
    /// a na żądanie zgaśnięcie (<see cref="Blackout"/>). Jasność lampy, światła i brzęczenia idą razem.
    /// </summary>
    public sealed class LightFlicker : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Light targetLight;
        [SerializeField] private Renderer lampRenderer;
        [SerializeField] private Color emissionColor = new Color(0.8f, 0.9f, 1f);
        [SerializeField] private float emissionIntensity = 2f;

        [Header("Dźwięk")]
        [SerializeField] private AudioSource buzzSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip lightOutClip;

        [Header("Drganie")]
        [SerializeField, Range(0f, 0.5f)] private float noiseAmount = 0.06f;
        [SerializeField] private float noiseSpeed = 9f;

        [Header("Serie mignięć")]
        [SerializeField] private Vector2 burstInterval = new Vector2(8f, 20f);
        [SerializeField] private Vector2Int burstFlickers = new Vector2Int(2, 6);

        private float _baseIntensity;
        private float _baseBuzzVolume;
        private float _nextBurstTime;
        private float _noiseSeed;
        private bool _overridden;
        private Coroutine _routine;
        private MaterialPropertyBlock _block;

        public bool IsBlackedOut { get; private set; }

        private void Awake()
        {
            _baseIntensity = targetLight != null ? targetLight.intensity : 1f;
            _baseBuzzVolume = buzzSource != null ? buzzSource.volume : 0f;
            _noiseSeed = Random.value * 100f;
            ScheduleBurst();
        }

        private void Update()
        {
            if (_overridden) return;

            if (Time.time >= _nextBurstTime)
            {
                _routine = StartCoroutine(BurstRoutine());
                return;
            }

            float n = Mathf.PerlinNoise(Time.time * noiseSpeed, _noiseSeed);
            Apply(1f - noiseAmount * n);
        }

        /// <summary>Gaśnie na <paramref name="duration"/> s (z trzaskiem) i wraca z mignięciami.</summary>
        public void Blackout(float duration)
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(BlackoutRoutine(duration));
        }

        private IEnumerator BurstRoutine()
        {
            _overridden = true;
            int count = Random.Range(burstFlickers.x, burstFlickers.y + 1);
            for (int i = 0; i < count; i++)
            {
                Apply(Random.Range(0f, 0.3f));
                yield return new WaitForSeconds(Random.Range(0.02f, 0.08f));
                Apply(Random.Range(0.8f, 1f));
                yield return new WaitForSeconds(Random.Range(0.03f, 0.15f));
            }
            Apply(1f);
            ScheduleBurst();
            _overridden = false;
            _routine = null;
        }

        private IEnumerator BlackoutRoutine(float duration)
        {
            _overridden = true;
            IsBlackedOut = true;

            if (sfxSource != null && lightOutClip != null) sfxSource.PlayOneShot(lightOutClip);
            Apply(1.4f);
            yield return new WaitForSeconds(0.04f);
            Apply(0.2f);
            yield return new WaitForSeconds(0.05f);
            Apply(0f);

            yield return new WaitForSeconds(duration);

            // Powrót: kilka nierównych mignięć.
            for (int i = 0; i < 4; i++)
            {
                Apply(Random.Range(0.4f, 1f));
                yield return new WaitForSeconds(Random.Range(0.03f, 0.09f));
                Apply(0f);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.25f));
            }
            Apply(1f);

            IsBlackedOut = false;
            ScheduleBurst();
            _overridden = false;
            _routine = null;
        }

        private void ScheduleBurst() => _nextBurstTime = Time.time + Random.Range(burstInterval.x, burstInterval.y);

        private void Apply(float level)
        {
            if (targetLight != null) targetLight.intensity = _baseIntensity * level;
            if (buzzSource != null) buzzSource.volume = _baseBuzzVolume * Mathf.Clamp01(level);

            if (lampRenderer != null)
            {
                _block ??= new MaterialPropertyBlock();
                lampRenderer.GetPropertyBlock(_block);
                _block.SetColor(EmissionColorId, emissionColor * (emissionIntensity * level));
                lampRenderer.SetPropertyBlock(_block);
            }
        }
    }
}
