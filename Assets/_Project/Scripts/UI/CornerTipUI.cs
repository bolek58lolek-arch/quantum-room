using TMPro;
using UnityEngine;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Krótka wskazówka w rogu ekranu na początku każdej komory (po planszy wejścia),
    /// np. że w kartkach na podłodze mogą być podpowiedzi. Znika sama.
    /// </summary>
    public sealed class CornerTipUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text text;
        [SerializeField] private ChamberIntroUI intro;
        [TextArea(2, 4)]
        [SerializeField] private string message =
            "WSKAZÓWKA\nKartki leżące na podłodze mogą zawierać podpowiedzi do zagadki.";
        [SerializeField] private float delayAfterIntro = 1.5f;
        [SerializeField] private float duration = 9f;
        [SerializeField] private float fadeSpeed = 2f;

        private float _showAt = -1f, _hideAt = -1f;
        private bool _scheduled;

        private void Start()
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            text.text = message;
        }

        private void Update()
        {
            bool introPlaying = intro != null && intro.IsPlaying;
            if (!_scheduled && !introPlaying)
            {
                _scheduled = true;
                _showAt = Time.time + delayAfterIntro;
                _hideAt = _showAt + duration;
            }

            bool visible = _scheduled && Time.time >= _showAt && Time.time < _hideAt && !GameState.IsPaused;
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * fadeSpeed);
        }
    }
}
