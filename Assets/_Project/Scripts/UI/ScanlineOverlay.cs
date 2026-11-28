using UnityEngine;
using UnityEngine.UI;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Linie skanowania i lekkie migotanie monitora CRT. Tekstura generowana w kodzie (bez assetów).
    /// Umieść jako ostatnie dziecko Canvasa (na wierzchu), na RawImage rozciągniętym na cały ekran.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RawImage))]
    public sealed class ScanlineOverlay : MonoBehaviour
    {
        [SerializeField] private float lineSpacing = 4f;
        [SerializeField, Range(0f, 1f)] private float darkness = 0.35f;
        [SerializeField, Range(0f, 0.2f)] private float flicker = 0.05f;
        [SerializeField] private float scrollSpeed = 6f;

        private RawImage _image;
        private RectTransform _rect;
        private Texture2D _texture;

        private void OnEnable()
        {
            _image = GetComponent<RawImage>();
            _rect = (RectTransform)transform;
            _image.raycastTarget = false;

            if (_texture == null)
            {
                _texture = new Texture2D(1, 4, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Repeat,
                    hideFlags = HideFlags.DontSave
                };
                _texture.SetPixels(new[] { Color.clear, Color.clear, new Color(0, 0, 0, 0.6f), Color.black });
                _texture.Apply();
            }
            _image.texture = _texture;
        }

        private void OnDisable()
        {
            if (_texture != null) DestroyImmediate(_texture);
            _texture = null;
        }

        private void Update()
        {
            float lines = Mathf.Max(1f, _rect.rect.height / lineSpacing);
            float offset = Application.isPlaying ? Time.time * scrollSpeed / lineSpacing : 0f;
            _image.uvRect = new Rect(0f, offset % 1f, 1f, lines);

            float alpha = darkness;
            if (Application.isPlaying) alpha += (Mathf.PerlinNoise(Time.time * 12f, 0.5f) - 0.5f) * 2f * flicker;
            _image.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        }
    }
}
