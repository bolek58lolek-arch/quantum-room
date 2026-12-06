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

        [Tooltip("Dodatkowe świetlówki sterowane razem z główną (migają i gasną synchronicznie).")]
        [SerializeField] private Light[] extraLights = new Light[0];
        [SerializeField] private Renderer[] extraLampRenderers = new Renderer[0];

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
        private float[] _extraBaseIntensities;
        private Color _baseLightColor = Color.white;
        private Color[] _extraBaseColors;
        private Color _tint; // bieżący kolor świecenia lamp (zmieniany przy błysku koloru)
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
            if (targetLight != null) _baseLightColor = targetLight.color;
            _extraBaseIntensities = new float[extraLights.Length];
            _extraBaseColors = new Color[extraLights.Length];
            for (int i = 0; i < extraLights.Length; i++)
            {
                _extraBaseIntensities[i] = extraLights[i] != null ? extraLights[i].intensity : 1f;
                _extraBaseColors[i] = extraLights[i] != null ? extraLights[i].color : Color.white;
            }
            _tint = emissionColor;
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

        /// <summary>
        /// Kilka mignięć w podanym kolorze (np. zielonym po otwarciu drzwi), potem płynny powrót
        /// do zwykłego światła. Przerywa trwające zgaśnięcie.
        /// </summary>
        public void FlashColor(Color color, int flashes = 4)
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(ColorFlashRoutine(color, flashes));
        }

        private IEnumerator ColorFlashRoutine(Color color, int flashes)
        {
            _overridden = true;
            SetColorBlend(color, 0f);

            for (int i = 0; i < flashes; i++)
            {
                Apply(1.7f);
                yield return new WaitForSeconds(0.16f);
                Apply(0.12f);
                yield return new WaitForSeconds(0.11f);
            }

            // Zielona poświata chwilę trwa, potem kolor i jasność wracają do normy.
            Apply(1.3f);
            yield return new WaitForSeconds(0.6f);
            const float fade = 1.4f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / fade)
            {
                SetColorBlend(color, t);
                Apply(Mathf.Lerp(1.3f, 1f, t));
                yield return null;
            }

            SetColorBlend(color, 1f);
            Apply(1f);
            IsBlackedOut = false;
            ScheduleBurst();
            _overridden = false;
            _routine = null;
        }

        /// <summary>Mieszanka koloru błysku z własnym kolorem każdej lampy: 0 = sam błysk, 1 = zwykłe światło.</summary>
        private void SetColorBlend(Color flash, float toBase)
        {
            if (targetLight != null) targetLight.color = Color.Lerp(flash, _baseLightColor, toBase);
            for (int i = 0; i < extraLights.Length; i++)
                if (extraLights[i] != null) extraLights[i].color = Color.Lerp(flash, _extraBaseColors[i], toBase);
            _tint = Color.Lerp(flash, emissionColor, toBase);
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

            for (int i = 0; i < extraLights.Length; i++)
                if (extraLights[i] != null) extraLights[i].intensity = _extraBaseIntensities[i] * level;

            SetEmission(lampRenderer, level);
            foreach (var r in extraLampRenderers) SetEmission(r, level);
        }

        private void SetEmission(Renderer r, float level)
        {
            if (r == null) return;
            _block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_block);
            _block.SetColor(EmissionColorId, _tint * (emissionIntensity * level));
            r.SetPropertyBlock(_block);
        }
    }
}
