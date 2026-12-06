using System.IO;
using QuantumRoom.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Buduje scenę MainMenu w stylu terminala.
    /// Menu: Quantum Room → Zbuduj menu główne.
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        [MenuItem("Quantum Room/Zbuduj menu główne", priority = 8)]
        public static void Build() => Build(askOverwrite: true);

        internal static void Build(bool askOverwrite)
        {
            if (askOverwrite && IsPlaying()) return;
            if (!MenuUiKit.EnsureTmpReady()) return;

            if (askOverwrite)
            {
                if (File.Exists(MenuUiKit.MainMenuScenePath) && !EditorUtility.DisplayDialog("MainMenu już istnieje",
                        "Scena MainMenu zostanie zbudowana od nowa. Kontynuować?", "Nadpisz", "Anuluj"))
                    return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var font = GetOrCreateTerminalFont();

            // Kamera i dźwięk tła
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            // Bez szumu tła – tylko muzyka.

            // Muzyka menu – ta sama synteza, spokojniejsza wersja (rzadsze dysonanse)
            var musicGo = new GameObject("Music");
            var musicSource = musicGo.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            var music = musicGo.AddComponent<QuantumRoom.Atmosphere.ProceduralMusic>();
            var musicSo = new SerializedObject(music);
            musicSo.FindProperty("calm").boolValue = true;
            musicSo.ApplyModifiedPropertiesWithoutUndo();

            // Canvas
            var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var canvas = (RectTransform)canvasGo.transform;

            MenuUiKit.Stretch("Background", canvas, TermBackground);

            // Strona główna
            var page = MenuUiKit.CenteredPanel("MainPage", canvas, 1100, 860);
            UiText("Title", page, 0, 40, 1100, 140, 120, TermAccent, TextAlignmentOptions.Center, font, "QUANTUM ROOM");
            UiText("Subtitle", page, 0, 180, 1100, 50, 34, TermDim, TextAlignmentOptions.Center, font, "EKSPERYMENTY Z OBLICZEŃ KWANTOWYCH");
            UiImage("Line", page, 250, 250, 600, 2, TermDim);
            var boot = UiText("Boot", page, 250, 275, 700, 130, 26, TermText, TextAlignmentOptions.TopLeft, font);

            var start = MenuUiKit.MenuButton("StartButton", page, 300, 425, 500, 70, font, "[ ROZPOCZNIJ ]");
            var roomSelect = MenuUiKit.MenuButton("RoomSelectButton", page, 300, 510, 500, 70, font, "[ WYBÓR KOMORY ]");
            var settingsButton = MenuUiKit.MenuButton("SettingsButton", page, 300, 595, 500, 70, font, "[ USTAWIENIA ]");
            var quit = MenuUiKit.MenuButton("QuitButton", page, 300, 680, 500, 70, font, "[ WYJŚCIE ]");

            // Wybór komory
            var roomPanel = MenuUiKit.CenteredPanel("RoomPanel", canvas, 900, 800, TermBackground);
            UiImage("Frame", roomPanel, 0, 0, 900, 4, TermDim);
            UiText("Title", roomPanel, 0, 24, 900, 70, 50, TermAccent, TextAlignmentOptions.Center, font, "WYBÓR KOMORY");
            int roomCount = QuantumRoom.RoomCatalog.Rooms.Length;
            var roomButtons = new Button[roomCount];
            var roomLabels = new TextMeshProUGUI[roomCount];
            for (int i = 0; i < roomCount; i++)
            {
                var (button, label) = UiButton($"Room{i + 1}", roomPanel, 100, 110 + i * 74, 700, 62, font, startActive: true);
                label.fontSize = 30;
                label.text = QuantumRoom.RoomCatalog.Rooms[i].Title;
                roomButtons[i] = button;
                roomLabels[i] = label;
            }
            var roomBack = MenuUiKit.MenuButton("RoomBackButton", roomPanel, 250, 712, 400, 62, font, "[ WRÓĆ ]");

            UiText("Footer", page, 0, 790, 1100, 40, 22, TermDim, TextAlignmentOptions.Center, font,
                "Prototyp v0.7   ·   [↑/↓] wybór   [Enter] potwierdź");

            var settings = MenuUiKit.BuildSettingsPanel(canvas, font);

            AddScanlines(canvas);

            // Wygaszenie (na samym wierzchu)
            var fadeRect = MenuUiKit.Stretch("Fade", canvas, Color.black);
            var fade = fadeRect.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 1f;

            var menu = canvasGo.AddComponent<MainMenuUI>();
            SetRef(menu, "mainPage", page.gameObject);
            SetRef(menu, "settings", settings);
            SetRef(menu, "startButton", start);
            SetRef(menu, "settingsButton", settingsButton);
            SetRef(menu, "quitButton", quit);
            SetRef(menu, "roomSelectButton", roomSelect);
            SetRef(menu, "roomPanel", roomPanel.gameObject);
            SetRefArray(menu, "roomButtons", roomButtons);
            SetRefArray(menu, "roomLabels", roomLabels);
            SetRef(menu, "roomBackButton", roomBack);
            SetRef(menu, "bootText", boot);
            SetRef(menu, "fade", fade);

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem.AddComponent<InputSystemUIInputModule>(); // Reset() przypisuje domyślne akcje UI

            Directory.CreateDirectory(Path.GetDirectoryName(MenuUiKit.MainMenuScenePath));
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), MenuUiKit.MainMenuScenePath);
            MenuUiKit.UpdateBuildSettings();

            Debug.Log($"Quantum Room: zbudowano scenę {MenuUiKit.MainMenuScenePath}.");
        }
    }
}
