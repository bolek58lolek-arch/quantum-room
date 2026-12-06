using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>
    /// Hologram sfery Blocha: strzałka pokazuje stan kubitu. |0⟩ = biegun górny, |1⟩ = dolny,
    /// |+⟩/|−⟩ na osi x, faza = obrót wokół osi pionowej. Stan mieszany (pomiar w środku obwodu) = krótsza strzałka.
    /// </summary>
    public sealed class BlochSphereView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Obiekt obracany tak, by jego lokalne +Y wskazywało stan; skala = długość wektora Blocha.")]
        [SerializeField] private Transform arrowPivot;
        [SerializeField] private Renderer[] arrowRenderers;
        [SerializeField] private Transform rings;
        [SerializeField] private Renderer shellRenderer;
        [SerializeField] private Light glow;
        [SerializeField] private Color arrowColor = new Color(1f, 0.75f, 0.3f);
        [SerializeField] private Color collapseColor = new Color(1f, 1f, 1f);
        [SerializeField] private float followSpeed = 5f;
        [SerializeField] private float ringSpin = 6f;

        private Vector3 _targetDir = Vector3.up;
        private float _targetLength = 1f;
        private Vector3 _dir = Vector3.up;
        private float _length = 1f;
        private float _flash;
        private bool _flicker;
        private float _baseGlow;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _baseGlow = glow != null ? glow.intensity : 0f;
        }

        /// <summary>
        /// Wektor Blocha (x, y, z) w konwencji fizycznej; z = góra. Stanowisko ogląda się od strony +Z lokalnego,
        /// więc oś x idzie w −X (|+⟩ po prawej ręce gracza), y w +Z (do gracza) – układ pozostaje prawoskrętny.
        /// </summary>
        public void SetBloch(double x, double y, double z)
        {
            var v = new Vector3(-(float)x, (float)z, (float)y);
            _targetLength = Mathf.Clamp01(v.magnitude);
            if (_targetLength > 1e-3f) _targetDir = v / v.magnitude;
            _flicker = false;
        }

        /// <summary>Losowe drgania strzałki podczas pomiaru (czysto wizualne).</summary>
        public void StartFlicker() => _flicker = true;

        /// <summary>Kolaps po pomiarze: strzałka skacze na biegun wyniku i błyska.</summary>
        public void ShowCollapse(int result)
        {
            _flicker = false;
            _targetDir = result == 0 ? Vector3.up : Vector3.down;
            _targetLength = 1f;
            _dir = _targetDir;
            _length = 1f;
            _flash = 1f;
        }

        private void Update()
        {
            if (_flicker)
            {
                _dir = Vector3.Slerp(_dir, Random.onUnitSphere, Time.deltaTime * 18f).normalized;
                _length = Mathf.Lerp(_length, Random.Range(0.3f, 1f), Time.deltaTime * 10f);
            }
            else
            {
                _dir = Vector3.Slerp(_dir, _targetDir, Time.deltaTime * followSpeed).normalized;
                _length = Mathf.Lerp(_length, _targetLength, Time.deltaTime * followSpeed);
            }

            if (arrowPivot != null)
            {
                arrowPivot.localRotation = Quaternion.FromToRotation(Vector3.up, _dir);
                arrowPivot.localScale = Vector3.one * Mathf.Max(0.04f, _length);
            }
            if (rings != null) rings.Rotate(0f, ringSpin * Time.deltaTime, 0f, Space.Self);

            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 1.5f);
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 2.3f) + (_flicker ? Random.Range(-0.3f, 0.3f) : 0f);
            if (glow != null) glow.intensity = _baseGlow * (pulse + _flash * 2f);

            var c = Color.Lerp(arrowColor, collapseColor, _flash);
            _block ??= new MaterialPropertyBlock();
            foreach (var r in arrowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(EmissionColorId, c * (2f + _flash * 4f));
                r.SetPropertyBlock(_block);
            }
        }
    }
}
