using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace QuantumRoom.UI
{
    /// <summary>Menu główne: Rozpocznij / Ustawienia / Wyjście, z wygaszeniem przy starcie gry.</summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject mainPage;
        [SerializeField] private SettingsPanelUI settings;
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text bootText;
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private float fadeDuration = 1.2f;
        [SerializeField] private float charsPerSecond = 45f;

        [TextArea(2, 6)]
        [SerializeField] private string bootMessage =
            "> Ośrodek badawczy Q-LAB\n> Sesja 08 – uczestnik: nieznany\n> Komora eksperymentalna gotowa_";

        private bool _starting;

        private void Awake()
        {
            startButton.onClick.AddListener(StartGame);
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(SceneFlow.Quit);
            settings.Closed += ShowMainPage;
            settings.gameObject.SetActive(false);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            fade.alpha = 1f;
            StartCoroutine(Intro());
            ShowMainPage();
        }

        private void Update()
        {
            if (settings.IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                settings.Close();
        }

        private IEnumerator Intro()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / fadeDuration)
            {
                fade.alpha = 1f - t;
                yield return null;
            }
            fade.alpha = 0f;
            fade.blocksRaycasts = false;

            bootText.text = bootMessage;
            bootText.maxVisibleCharacters = 0;
            bootText.ForceMeshUpdate();
            int total = bootText.textInfo.characterCount;
            for (float shown = 0f; shown < total; shown += charsPerSecond * Time.deltaTime)
            {
                bootText.maxVisibleCharacters = (int)shown;
                yield return null;
            }
            bootText.maxVisibleCharacters = int.MaxValue;
        }

        private void StartGame()
        {
            if (_starting) return;
            _starting = true;
            StartCoroutine(FadeOutAndLoad());
        }

        private IEnumerator FadeOutAndLoad()
        {
            fade.blocksRaycasts = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / fadeDuration)
            {
                fade.alpha = t;
                AudioListener.volume = GameSettings.MasterVolume * (1f - t);
                yield return null;
            }
            fade.alpha = 1f;
            AudioListener.volume = GameSettings.MasterVolume;
            SceneFlow.LoadGame();
        }

        private void OpenSettings()
        {
            mainPage.SetActive(false);
            settings.Open();
        }

        private void ShowMainPage()
        {
            mainPage.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }
    }
}
