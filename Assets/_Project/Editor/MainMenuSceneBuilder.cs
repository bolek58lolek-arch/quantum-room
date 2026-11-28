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
            AddAudio(camGo, Clip("amb_room_hum"), loop: true, volume: 0.25f, spatial: 0f, minDistance: 1f, maxDistance: 10f);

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
            UiText("Subtitle", page, 0, 180, 1100, 50, 34, TermDim, TextAlignmentOptions.Center, font, "EKSPERYMENT 01: SUPERPOZYCJA");
            UiImage("Line", page, 250, 250, 600, 2, TermDim);
            var boot = UiText("Boot", page, 250, 275, 700, 130, 26, TermText, TextAlignmentOptions.TopLeft, font);

            var start = MenuUiKit.MenuButton("StartButton", page, 300, 450, 500, 76, font, "[ ROZPOCZNIJ ]");
            var settingsButton = MenuUiKit.MenuButton("SettingsButton", page, 300, 546, 500, 76, font, "[ USTAWIENIA ]");
            var quit = MenuUiKit.MenuButton("QuitButton", page, 300, 642, 500, 76, font, "[ WYJŚCIE ]");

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
            SetRef(menu, "bootText", boot);
            SetRef(menu, "fade", fade);

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            Directory.CreateDirectory(Path.GetDirectoryName(MenuUiKit.MainMenuScenePath));
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), MenuUiKit.MainMenuScenePath);
            MenuUiKit.UpdateBuildSettings();

            Debug.Log($"Quantum Room: zbudowano scenę {MenuUiKit.MainMenuScenePath}.");
        }
    }
}
