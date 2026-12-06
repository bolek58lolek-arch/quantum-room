using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace QuantumRoom.Player
{
    /// <summary>
    /// Podczas kucania podświetla wszystkie obiekty, z którymi można wejść w interakcję (komputer, drzwi, notatki).
    /// Podświetlenie to dodatkowy, półprzezroczysty materiał (addytywny, pulsujący) dopięty do rendererów obiektu –
    /// nie rusza ich własnych materiałów ani MaterialPropertyBlocków.
    /// </summary>
    public sealed class InteractableHighlighter : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private FirstPersonController controller;
        [SerializeField] private PlayerFocus focus;
        [Tooltip("Przezroczysty, addytywny materiał URP Unlit (tworzony przez budowniczego sceny).")]
        [SerializeField] private Material highlightMaterial;
        [SerializeField] private Color color = new Color(0.45f, 1f, 0.65f);
        [SerializeField] private Vector2 alphaRange = new Vector2(0.12f, 0.4f);
        [SerializeField] private float pulseSpeed = 3f;
        [SerializeField] private float rescanInterval = 0.5f;

        private readonly Dictionary<Renderer, Material[]> _highlighted = new Dictionary<Renderer, Material[]>();
        private readonly HashSet<Renderer> _wanted = new HashSet<Renderer>();
        private Material _material;
        private float _nextScan;

        public bool IsActive { get; private set; }

        private void Awake()
        {
            if (controller == null) controller = GetComponent<FirstPersonController>();
            if (focus == null) focus = GetComponent<PlayerFocus>();
            // Kopia – pulsowanie nie zmienia assetu materiału.
            if (highlightMaterial != null) _material = new Material(highlightMaterial);
        }

        private void OnDisable() => ClearAll();

        private void OnDestroy()
        {
            ClearAll();
            if (_material != null) Destroy(_material);
        }

        private void Update()
        {
            if (_material == null) return;

            bool active = controller != null && controller.IsCrouching && !GameState.IsPaused
                          && (focus == null || !focus.IsFocused);

            if (!active)
            {
                if (IsActive) ClearAll();
                IsActive = false;
                return;
            }

            if (!IsActive || Time.time >= _nextScan)
            {
                Rescan();
                _nextScan = Time.time + rescanInterval;
            }
            IsActive = true;

            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
            var c = color;
            c.a = Mathf.Lerp(alphaRange.x, alphaRange.y, k);
            _material.SetColor(BaseColorId, c);
        }

        /// <summary>Szuka aktywnych obiektów interaktywnych (mogą się zmieniać, np. po otwarciu drzwi).</summary>
        private void Rescan()
        {
            _wanted.Clear();
            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var behaviour in behaviours)
            {
                if (behaviour is not IInteractable interactable || !interactable.CanInteract) continue;
                foreach (var r in behaviour.GetComponentsInChildren<Renderer>())
                {
                    // Tylko zwykłe siatki – bez tekstów 3D (TextMeshPro też używa MeshRenderer) i cząsteczek.
                    if (r is MeshRenderer && r.enabled && r.GetComponent<TMP_Text>() == null)
                        _wanted.Add(r);
                }
            }

            // Zdejmij z tych, które przestały być interaktywne.
            var toRemove = new List<Renderer>();
            foreach (var pair in _highlighted)
                if (pair.Key == null || !_wanted.Contains(pair.Key)) toRemove.Add(pair.Key);
            foreach (var r in toRemove) Restore(r);

            // Dodaj nowe.
            foreach (var r in _wanted)
            {
                if (_highlighted.ContainsKey(r)) continue;
                var original = r.sharedMaterials;
                var withGlow = new Material[original.Length + 1];
                original.CopyTo(withGlow, 0);
                withGlow[original.Length] = _material;
                _highlighted[r] = original;
                r.sharedMaterials = withGlow;
            }
        }

        private void Restore(Renderer r)
        {
            if (r != null && _highlighted.TryGetValue(r, out var original)) r.sharedMaterials = original;
            _highlighted.Remove(r);
        }

        private void ClearAll()
        {
            foreach (var pair in _highlighted)
                if (pair.Key != null) pair.Key.sharedMaterials = pair.Value;
            _highlighted.Clear();
        }
    }
}
