using System.Collections;
using QuantumRoom.Player;
using TMPro;
using UnityEngine;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Podgląd znalezionej notatki: kartka na środku ekranu, ruch i interakcja wyłączone.
    /// Zamknięcie: E, Esc lub Tab.
    /// </summary>
    public sealed class NoteViewerUI : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text text;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private float fadeDuration = 0.25f;

        private int _openedFrame = -1;
        private Coroutine _fade;

        public bool IsOpen { get; private set; }

        /// <summary>Klatka, w której notatkę zamknięto – Esc z tej klatki nie może już otworzyć pauzy.</summary>
        public int ClosedFrame { get; private set; } = -1;

        public bool BlocksPause => IsOpen || ClosedFrame == Time.frameCount;

        private void Awake()
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.gameObject.SetActive(false);
        }

        public void Show(string noteText)
        {
            if (IsOpen || GameState.IsPaused) return;
            IsOpen = true;
            _openedFrame = Time.frameCount;

            controller.ControlsEnabled = false;
            interactor.InteractionEnabled = false;

            text.text = noteText;
            group.gameObject.SetActive(true);
            if (sfxSource != null && openClip != null) sfxSource.PlayOneShot(openClip);
            StartFade(1f);
        }

        private void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame || GameState.IsPaused) return;
            if (input.InteractPressed || input.BackPressed || input.PausePressed) Close();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            ClosedFrame = Time.frameCount;
            controller.ControlsEnabled = true;
            StartFade(0f);
            // Interakcję włączamy w następnej klatce – inaczej to samo E od razu otworzyłoby notatkę ponownie.
            StartCoroutine(EnableInteractionNextFrame());
        }

        private IEnumerator EnableInteractionNextFrame()
        {
            yield return null;
            if (!IsOpen) interactor.InteractionEnabled = true;
        }

        private void StartFade(float target)
        {
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Fade(target));
        }

        private IEnumerator Fade(float target)
        {
            float start = group.alpha;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeDuration)
            {
                group.alpha = Mathf.Lerp(start, target, t);
                yield return null;
            }
            group.alpha = target;
            if (target <= 0f) group.gameObject.SetActive(false);
            _fade = null;
        }
    }
}
