using QuantumRoom.Player;
using QuantumRoom.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumRoom.Gameplay
{
    /// <summary>
    /// Kartka do przeczytania – fragment historii komory. Delikatnie pulsuje, dopóki gracz jej nie przeczyta.
    /// Przeczytanie zapisuje się w postępie (licznik notatek w menu i na ekranie końcowym).
    /// </summary>
    public sealed class ReadableNote : MonoBehaviour, IInteractable
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private string prompt = "Przeczytaj notatkę";
        [TextArea(4, 12)]
        [SerializeField] private string text;
        [SerializeField] private NoteViewerUI viewer;
        [Tooltip("Czy przeczytanie liczy się jako notatka komory (licznik w menu i na ekranie końcowym).")]
        [SerializeField] private bool countsAsStoryNote = true;

        [Header("Pulsowanie")]
        [SerializeField] private Renderer noteRenderer;
        [SerializeField] private Color glowColor = new Color(1f, 0.85f, 0.55f);
        [SerializeField] private float glowMin = 0.05f;
        [SerializeField] private float glowMax = 0.6f;
        [SerializeField] private float glowSpeed = 2f;

        [Header("Świecąca obwódka")]
        [Tooltip("Ramka wystająca spod kartki – świeci mocniej niż sama kartka (bloom), po przeczytaniu przygasa.")]
        [SerializeField] private Renderer outlineRenderer;
        [SerializeField] private Light outlineLight;
        [SerializeField] private float outlineMin = 0.6f;
        [SerializeField] private float outlineMax = 3.5f;

        private MaterialPropertyBlock _block;
        private MaterialPropertyBlock _outlineBlock;
        private float _lightBase;
        private bool _read;

        public string Prompt => prompt;
        public bool CanInteract => isActiveAndEnabled && !string.IsNullOrEmpty(text);

        private void Awake()
        {
            if (viewer == null) viewer = FindAnyObjectByType<NoteViewerUI>();
            if (noteRenderer == null) noteRenderer = GetComponent<Renderer>();
            _read = countsAsStoryNote && RoomCatalog.IsNoteFound(SceneManager.GetActiveScene().name);
            if (outlineLight != null) _lightBase = outlineLight.intensity;
        }

        private void Update()
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * glowSpeed);
            if (noteRenderer != null) SetGlow(_read ? glowMin : Mathf.Lerp(glowMin, glowMax, wave));

            if (outlineRenderer != null)
            {
                float level = _read ? outlineMin * 0.5f : Mathf.Lerp(outlineMin, outlineMax, wave);
                _outlineBlock ??= new MaterialPropertyBlock();
                outlineRenderer.GetPropertyBlock(_outlineBlock);
                _outlineBlock.SetColor(EmissionColorId, glowColor * level);
                outlineRenderer.SetPropertyBlock(_outlineBlock);
            }
            if (outlineLight != null) outlineLight.intensity = _lightBase * (_read ? 0.3f : 0.6f + 0.4f * wave);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (viewer == null) return;
            viewer.Show(text);
            _read = true;
            if (countsAsStoryNote) RoomCatalog.MarkNoteFound(SceneManager.GetActiveScene().name);
        }

        private void SetGlow(float level)
        {
            if (noteRenderer == null) return;
            _block ??= new MaterialPropertyBlock();
            noteRenderer.GetPropertyBlock(_block);
            _block.SetColor(EmissionColorId, glowColor * level);
            noteRenderer.SetPropertyBlock(_block);
        }
    }
}
