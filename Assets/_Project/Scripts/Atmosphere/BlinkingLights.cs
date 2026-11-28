using UnityEngine;

namespace QuantumRoom.Atmosphere
{
    /// <summary>
    /// Diody szafy serwerowej: każda miga niezależnie w losowym rytmie (część stale świeci, część „pracuje”).
    /// Emisja przez MaterialPropertyBlock – jeden wspólny materiał dla wszystkich diod.
    /// </summary>
    public sealed class BlinkingLights : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Renderer[] leds;
        [SerializeField] private Color[] palette =
        {
            new Color(0.2f, 1f, 0.35f), new Color(0.2f, 1f, 0.35f), new Color(1f, 0.65f, 0.1f)
        };
        [SerializeField] private float intensity = 2.5f;
        [SerializeField] private Vector2 interval = new Vector2(0.05f, 1.2f);
        [Tooltip("Część diod świeci bez przerwy.")]
        [SerializeField, Range(0f, 1f)] private float steadyFraction = 0.35f;

        private float[] _nextToggle;
        private bool[] _on;
        private bool[] _steady;
        private Color[] _colors;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            int n = leds != null ? leds.Length : 0;
            _nextToggle = new float[n];
            _on = new bool[n];
            _steady = new bool[n];
            _colors = new Color[n];
            _block = new MaterialPropertyBlock();

            for (int i = 0; i < n; i++)
            {
                _colors[i] = palette[Random.Range(0, palette.Length)];
                _steady[i] = Random.value < steadyFraction;
                _on[i] = _steady[i] || Random.value < 0.5f;
                _nextToggle[i] = Time.time + Random.Range(interval.x, interval.y);
                Apply(i);
            }
        }

        private void Update()
        {
            for (int i = 0; i < _on.Length; i++)
            {
                if (_steady[i] || Time.time < _nextToggle[i]) continue;
                _on[i] = !_on[i];
                // Krótkie błyski „aktywności” i dłuższe przerwy.
                _nextToggle[i] = Time.time + (_on[i] ? Random.Range(0.03f, 0.25f) : Random.Range(interval.x, interval.y));
                Apply(i);
            }
        }

        private void Apply(int i)
        {
            if (leds[i] == null) return;
            leds[i].GetPropertyBlock(_block);
            _block.SetColor(EmissionColorId, _on[i] ? _colors[i] * intensity : Color.black);
            leds[i].SetPropertyBlock(_block);
        }
    }
}
