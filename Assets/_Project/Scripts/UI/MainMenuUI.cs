using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace QuantumRoom.UI
{
    /// <summary>Menu główne: Rozpocznij / Wybór komory / Ustawienia / Wyjście, z wygaszeniem przy starcie gry.</summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject mainPage;
        [SerializeField] private SettingsPanelUI settings;
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Wybór komory")]
        [SerializeField] private Button roomSelectButton;
        [SerializeField] private GameObject roomPanel;
        [SerializeField] private Button[] roomButtons;
        [SerializeField] private TMP_Text[] roomLabels;
        [SerializeField] private Button roomBackButton;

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
            startButton.onClick.AddListener(() => LoadScene(SceneFlow.GameScene));
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(SceneFlow.Quit);
            settings.Closed += ShowMainPage;
            settings.gameObject.SetActive(false);

            if (roomSelectButton != null)
            {
                roomSelectButton.onClick.AddListener(OpenRoomSelect);
                roomBackButton.onClick.AddListener(ShowMainPage);
                for (int i = 0; i < roomButtons.Length; i++)
                {
                    if (i >= RoomCatalog.Rooms.Length) { roomButtons[i].gameObject.SetActive(false); continue; }
                    string scene = RoomCatalog.Rooms[i].Scene;
                    roomButtons[i].onClick.AddListener(() => LoadScene(scene));
                }
                roomPanel.SetActive(false);
            }
        }

        /// <summary>Lista komór: tylko te, które są w buildzie; ukończone oznaczone ✓.</summary>
        private void OpenRoomSelect()
        {
            mainPage.SetActive(false);
            roomPanel.SetActive(true);

            GameObject first = null;
            for (int i = 0; i < roomButtons.Length && i < RoomCatalog.Rooms.Length; i++)
            {
                var room = RoomCatalog.Rooms[i];
                bool available = Application.CanStreamedLevelBeLoaded(room.Scene);
                roomButtons[i].interactable = available;
                string mark = RoomCatalog.IsCompleted(room.Scene) ? "  ✓" : "";
                float best = RoomCatalog.GetBestTime(room.Scene);
                if (best > 0f) mark += $"  {RoomCatalog.FormatTime(best)}";
                if (RoomCatalog.IsNoteFound(room.Scene)) mark += "  · notatka";
                roomLabels[i].text = available ? $"[ {room.Title}{mark} ]" : $"{room.Title}  (brak sceny)";
                if (available && first == null) first = roomButtons[i].gameObject;
            }

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first ?? roomBackButton.gameObject);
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
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (settings.IsOpen) settings.Close();
            else if (roomPanel != null && roomPanel.activeSelf) ShowMainPage();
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

        private void LoadScene(string scene)
        {
            if (_starting) return;
            _starting = true;
            StartCoroutine(FadeOutAndLoad(scene));
        }

        private IEnumerator FadeOutAndLoad(string scene)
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
            SceneFlow.Load(scene);
        }

        private void OpenSettings()
        {
            mainPage.SetActive(false);
            settings.Open();
        }

        private void ShowMainPage()
        {
            if (roomPanel != null) roomPanel.SetActive(false);
            mainPage.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }
    }
}
