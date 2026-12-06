using QuantumRoom.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Panel ze sterowaniem. Pojawia się po planszy wejścia w pierwszej komorze (oraz w każdej innej,
    /// jeśli gracz jeszcze go nie widział) i sam znika po chwili. Klawisz H pokazuje / ukrywa go w dowolnym momencie.
    /// Chowa się przy komputerze, podczas czytania notatki i w pauzie.
    /// </summary>
    public sealed class ControlsHintUI : MonoBehaviour
    {
        private const string SeenKey = "tutorial.controlsSeen";

        [SerializeField] private CanvasGroup group;
        [SerializeField] private ChamberIntroUI intro;
        [SerializeField] private PlayerFocus focus;
        [SerializeField] private NoteViewerUI noteViewer;
        [SerializeField] private string firstScene = "Lab01";
        [SerializeField] private float autoHideAfter = 16f;
        [SerializeField] private float fadeSpeed = 4f;

        private bool _visible;
        private bool _autoPending;
        private float _hideTime = -1f;

        private void Start()
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            bool firstChamber = SceneManager.GetActiveScene().name == firstScene;
            _autoPending = firstChamber || PlayerPrefs.GetInt(SeenKey, 0) == 0;
        }

        private void Update()
        {
            bool introPlaying = intro != null && intro.IsPlaying;

            // Automatyczne pokazanie – dopiero gdy plansza wejścia się skończy.
            if (_autoPending && !introPlaying)
            {
                _autoPending = false;
                _visible = true;
                _hideTime = Time.time + autoHideAfter;
                PlayerPrefs.SetInt(SeenKey, 1);
                PlayerPrefs.Save();
            }

            if (_hideTime > 0f && Time.time >= _hideTime)
            {
                _visible = false;
                _hideTime = -1f;
            }

            if (!GameState.IsPaused && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            {
                _visible = !_visible;
                _hideTime = -1f; // ręczne przełączenie wyłącza automatyczne chowanie
                _autoPending = false;
            }

            bool blocked = GameState.IsPaused || introPlaying
                           || (focus != null && (focus.IsFocused || focus.IsTransitioning))
                           || (noteViewer != null && noteViewer.IsOpen);
            float target = _visible && !blocked ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * fadeSpeed);
        }
    }
}
