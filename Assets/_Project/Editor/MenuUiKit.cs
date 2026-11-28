using System.Collections.Generic;
using System.IO;
using QuantumRoom.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>Wspólne elementy menu (panel ustawień, suwaki, przełączniki) dla menu głównego i pauzy.</summary>
    internal static class MenuUiKit
    {
        internal const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        private static readonly Color ControlNormal = new Color(0.05f, 0.18f, 0.1f);
        private static readonly Color ControlHighlight = new Color(0.12f, 0.4f, 0.22f);

        /// <summary>Lista scen w buildzie: MainMenu (jeśli jest) jako pierwsza, potem komory.</summary>
        internal static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (File.Exists(MainMenuScenePath)) scenes.Add(new EditorBuildSettingsScene(MainMenuScenePath, true));
            if (File.Exists(ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            if (File.Exists(Lab02ScenePath)) scenes.Add(new EditorBuildSettingsScene(Lab02ScenePath, true));
            if (File.Exists(Lab03ScenePath)) scenes.Add(new EditorBuildSettingsScene(Lab03ScenePath, true));
            if (File.Exists(Lab04ScenePath)) scenes.Add(new EditorBuildSettingsScene(Lab04ScenePath, true));
            if (File.Exists(Lab05ScenePath)) scenes.Add(new EditorBuildSettingsScene(Lab05ScenePath, true));
            if (File.Exists(Lab06ScenePath)) scenes.Add(new EditorBuildSettingsScene(Lab06ScenePath, true));
            if (File.Exists(Lab07ScenePath)) scenes.Add(new EditorBuildSettingsScene(Lab07ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Pełnoekranowy RectTransform (rozciągnięty na rodzica).</summary>
        internal static RectTransform Stretch(string name, Transform parent, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            if (color.HasValue)
            {
                var img = go.AddComponent<Image>();
                img.color = color.Value;
            }
            return rt;
        }

        /// <summary>Panel o stałym rozmiarze na środku rodzica; dzieci pozycjonuje się od lewego górnego rogu.</summary>
        internal static RectTransform CenteredPanel(string name, Transform parent, float w, float h, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            if (color.HasValue)
            {
                var img = go.AddComponent<Image>();
                img.color = color.Value;
            }
            return rt;
        }

        internal static Slider UiSlider(string name, Transform parent, float x, float y, float w, float h, float min, float max)
        {
            var rt = UiRect(name, parent, x, y, w, h);
            var slider = rt.gameObject.AddComponent<Slider>();

            var bg = Stretch("Background", rt, TermBarBg);
            bg.GetComponent<Image>().raycastTarget = true;

            var fillArea = Stretch("Fill Area", rt);
            var fill = Stretch("Fill", fillArea, new Color(0.25f, 0.65f, 0.42f));
            fill.GetComponent<Image>().raycastTarget = false;

            var handleArea = Stretch("Handle Slide Area", rt);
            handleArea.offsetMin = new Vector2(10, 0);
            handleArea.offsetMax = new Vector2(-10, 0);
            var handle = Stretch("Handle", handleArea, Color.white);
            handle.sizeDelta = new Vector2(20, 16);
            var handleImage = handle.GetComponent<Image>();

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;

            var colors = slider.colors;
            colors.normalColor = new Color(0.35f, 0.8f, 0.5f);
            colors.highlightedColor = new Color(0.8f, 1f, 0.85f);
            colors.selectedColor = new Color(0.8f, 1f, 0.85f);
            colors.pressedColor = Color.white;
            slider.colors = colors;
            return slider;
        }

        internal static Toggle UiToggle(string name, Transform parent, float x, float y, float size)
        {
            var rt = UiRect(name, parent, x, y, size, size);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = Color.white;

            var check = Stretch("Checkmark", rt, TermAccent);
            check.offsetMin = new Vector2(8, 8);
            check.offsetMax = new Vector2(-8, -8);
            check.GetComponent<Image>().raycastTarget = false;

            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = check.GetComponent<Image>();
            var colors = toggle.colors;
            colors.normalColor = ControlNormal;
            colors.highlightedColor = ControlHighlight;
            colors.selectedColor = ControlHighlight;
            colors.pressedColor = new Color(0.3f, 0.75f, 0.45f);
            toggle.colors = colors;
            return toggle;
        }

        /// <summary>Panel ustawień 900×720 (wyśrodkowany, domyślnie aktywny – skrypty chowają go w Awake).</summary>
        internal static SettingsPanelUI BuildSettingsPanel(Transform parent, TMP_FontAsset font)
        {
            var panel = CenteredPanel("SettingsPanel", parent, 900, 720, TermBackground);
            UiImage("Frame", panel, 0, 0, 900, 4, TermDim);

            UiText("Title", panel, 0, 28, 900, 70, 50, TermAccent, TextAlignmentOptions.Center, font, "USTAWIENIA");

            const float labelX = 60, controlX = 400, valueX = 750;
            float[] rows = { 130, 210, 290, 370, 450 };

            UiText("SensitivityLabel", panel, labelX, rows[0], 330, 50, 30, TermText, TextAlignmentOptions.Left, font, "Czułość myszy");
            var sensitivity = UiSlider("Sensitivity", panel, controlX, rows[0] + 12, 330, 26, 0.02f, 0.4f);
            var sensitivityValue = UiText("SensitivityValue", panel, valueX, rows[0], 140, 50, 28, TermText, TextAlignmentOptions.Left, font);

            UiText("InvertLabel", panel, labelX, rows[1], 330, 50, 30, TermText, TextAlignmentOptions.Left, font, "Odwróć oś Y");
            var invert = UiToggle("InvertY", panel, controlX, rows[1] + 3, 44);

            UiText("FovLabel", panel, labelX, rows[2], 330, 50, 30, TermText, TextAlignmentOptions.Left, font, "Pole widzenia");
            var fov = UiSlider("FieldOfView", panel, controlX, rows[2] + 12, 330, 26, 50f, 90f);
            fov.wholeNumbers = true;
            var fovValue = UiText("FovValue", panel, valueX, rows[2], 140, 50, 28, TermText, TextAlignmentOptions.Left, font);

            UiText("BobLabel", panel, labelX, rows[3], 330, 50, 30, TermText, TextAlignmentOptions.Left, font, "Kołysanie głowy");
            var bob = UiToggle("HeadBob", panel, controlX, rows[3] + 3, 44);

            UiText("VolumeLabel", panel, labelX, rows[4], 330, 50, 30, TermText, TextAlignmentOptions.Left, font, "Głośność");
            var volume = UiSlider("Volume", panel, controlX, rows[4] + 12, 330, 26, 0f, 1f);
            var volumeValue = UiText("VolumeValue", panel, valueX, rows[4], 140, 50, 28, TermText, TextAlignmentOptions.Left, font);

            var (reset, _) = UiButton("ResetButton", panel, 60, 580, 370, 70, font, startActive: true);
            reset.GetComponentInChildren<TextMeshProUGUI>().text = "[ DOMYŚLNE ]";
            var (back, _) = UiButton("BackButton", panel, 470, 580, 370, 70, font, startActive: true);
            back.GetComponentInChildren<TextMeshProUGUI>().text = "[ WRÓĆ ]";

            var ui = panel.gameObject.AddComponent<SettingsPanelUI>();
            SetRef(ui, "sensitivity", sensitivity);
            SetRef(ui, "sensitivityValue", sensitivityValue);
            SetRef(ui, "invertY", invert);
            SetRef(ui, "fieldOfView", fov);
            SetRef(ui, "fieldOfViewValue", fovValue);
            SetRef(ui, "headBob", bob);
            SetRef(ui, "volume", volume);
            SetRef(ui, "volumeValue", volumeValue);
            SetRef(ui, "resetButton", reset);
            SetRef(ui, "backButton", back);
            return ui;
        }

        /// <summary>Przycisk menu z gotowym napisem.</summary>
        internal static Button MenuButton(string name, Transform parent, float x, float y, float w, float h, TMP_FontAsset font, string label)
        {
            var (button, text) = UiButton(name, parent, x, y, w, h, font, startActive: true);
            text.text = label;
            text.fontSize = 32;
            return button;
        }

        internal static bool EnsureTmpReady()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;
            EditorUtility.DisplayDialog("Brak TextMeshPro",
                "Najpierw zbuduj scenę Lab01 (Quantum Room → Zbuduj scenę Lab01) – zaimportuje ona zasoby TextMeshPro.",
                "OK");
            return false;
        }
    }
}
