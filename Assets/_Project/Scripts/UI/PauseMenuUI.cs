using QuantumRoom.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Menu pauzy (Esc / Start). Nie otwiera się przy komputerze (tam Esc wychodzi z terminala)
    /// ani na ekranie końcowym. Zatrzymuje czas i dźwięk.
    /// </summary>
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerFocus focus;
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private EndScreenUI endScreen;
        [SerializeField] private NoteViewerUI noteViewer;

        [Header("UI")]
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject mainPage;
        [SerializeField] private SettingsPanelUI settings;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            resumeButton.onClick.AddListener(Resume);
            settingsButton.onClick.AddListener(OpenSettings);
            mainMenuButton.onClick.AddListener(SceneFlow.LoadMainMenu);
            quitButton.onClick.AddListener(SceneFlow.Quit);
            settings.Closed += ShowMainPage;

            root.SetActive(false);
            settings.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (IsPaused) Unfreeze();
        }

        private void Update()
        {
            if (!input.PausePressed) return;

            if (!IsPaused)
            {
                bool busy = focus.IsFocused || focus.IsTransitioning || (endScreen != null && endScreen.IsShown)
                            || (noteViewer != null && noteViewer.BlocksPause);
                if (!busy) Pause();
            }
            else if (settings.IsOpen)
            {
                settings.Close();
            }
            else
            {
                Resume();
            }
        }

        public void Pause()
        {
            IsPaused = true;
            GameState.IsPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            controller.ControlsEnabled = false;
            interactor.InteractionEnabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            root.SetActive(true);
            ShowMainPage();
        }

        public void Resume()
        {
            if (!IsPaused) return;
            if (settings.IsOpen) settings.Close();
            root.SetActive(false);

            Unfreeze();
            controller.ControlsEnabled = true;
            interactor.InteractionEnabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void Unfreeze()
        {
            IsPaused = false;
            GameState.IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSettings.Save();
        }

        private void OpenSettings()
        {
            mainPage.SetActive(false);
            settings.Open();
        }

        private void ShowMainPage()
        {
            mainPage.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }
    }
}
