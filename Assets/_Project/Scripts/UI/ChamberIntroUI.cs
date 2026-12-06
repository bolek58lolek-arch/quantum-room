using System.Collections;
using QuantumRoom.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Wejście do komory: czarny ekran z numerem i nazwą komory (efekt pisania),
    /// potem powolne rozjaśnienie – jak przebudzenie. Ruch odblokowuje się, gdy obraz zaczyna się pojawiać.
    /// </summary>
    public sealed class ChamberIntroUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip typeClip;

        [SerializeField] private float charsPerSecond = 22f;
        [SerializeField] private float holdTime = 1.4f;
        [SerializeField] private float fadeDuration = 2.2f;

        public bool IsPlaying { get; private set; }

        private void Start()
        {
            if (!RoomCatalog.TryGetLabels(SceneManager.GetActiveScene().name, out string number, out string roomName))
            {
                group.gameObject.SetActive(false);
                return;
            }
            StartCoroutine(Sequence($"KOMORA {number}", roomName.ToUpperInvariant()));
        }

        private IEnumerator Sequence(string title, string subtitle)
        {
            IsPlaying = true;
            group.gameObject.SetActive(true);
            group.alpha = 1f;
            controller.ControlsEnabled = false;
            interactor.InteractionEnabled = false;

            titleText.text = string.Empty;
            subtitleText.text = string.Empty;
            yield return new WaitForSeconds(0.4f);

            yield return Type(titleText, title);
            yield return new WaitForSeconds(0.2f);
            yield return Type(subtitleText, subtitle);
            yield return new WaitForSeconds(holdTime);

            if (!GameState.IsPaused)
            {
                controller.ControlsEnabled = true;
                interactor.InteractionEnabled = true;
            }

            for (float t = 0f; t < 1f; t += Time.deltaTime / fadeDuration)
            {
                // Szybciej znika napis, wolniej czerń – obraz „wyostrza się” po przebudzeniu.
                titleText.alpha = subtitleText.alpha = 1f - Mathf.Clamp01(t * 3f);
                group.alpha = 1f - Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }

            group.alpha = 0f;
            group.gameObject.SetActive(false);
            IsPlaying = false;
        }

        private IEnumerator Type(TMP_Text target, string value)
        {
            for (int i = 1; i <= value.Length; i++)
            {
                target.text = value.Substring(0, i);
                if (sfxSource != null && typeClip != null && !char.IsWhiteSpace(value[i - 1]))
                    sfxSource.PlayOneShot(typeClip, 0.5f);
                yield return new WaitForSeconds(1f / charsPerSecond);
            }
        }
    }
}
