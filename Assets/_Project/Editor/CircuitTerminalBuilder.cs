using QuantumRoom.Gameplay;
using QuantumRoom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Terminal z edytorem obwodów (World Space Canvas 1280×782 na głównym monitorze).
    /// Układ zależy od liczby kubitów eksperymentu (1 lub 2):
    ///
    ///  ┌ nagłówek ───────────────────────────────────────────────────┐
    ///  │ opis / komunikaty                                            │
    ///  │ q0 |0⟩ ──[ ]──[ ]──[ ]──[ ]──▶M           ZAMEK: …            │
    ///  │ q1 |0⟩ ──[ ]──[ ]──[ ]──[ ]──▶M   (tylko przy 2 kubitach)     │
    ///  │ [H q0] [H q1] [X q0] … [CX 0→1]        legenda               │
    ///  │ STAN NA WYJŚCIU + paski P(…)      SPLĄTANIE    WYNIKI         │
    ///  │ [ URUCHOM × n ]                 [ WYCZYŚĆ ]                  │
    ///  └──────────────────────────────────────────────────────────────┘
    /// </summary>
    /// <summary>Kolory i nagłówek terminala z edytorem obwodów (domyślny: zielony terminal Q-LAB).</summary>
    internal sealed class TerminalTheme
    {
        public string Title = "Q-LAB // EDYTOR OBWODÓW";
        public Color Background = TermBackground;
        public Color Text = TermText;
        public Color Accent = TermAccent;
        public Color Dim = TermDim;
        public Color BarBg = TermBarBg;
        public Color Warning = new Color(1f, 0.7f, 0.25f);
        public Color Oracle = new Color(0.8f, 0.6f, 1f);
        public Color ButtonNormal = new Color(0.05f, 0.18f, 0.1f);
        public Color ButtonHighlighted = new Color(0.12f, 0.4f, 0.22f);
        public Color ButtonPressed = new Color(0.3f, 0.75f, 0.45f);
        public Color ButtonDisabled = new Color(0.05f, 0.08f, 0.06f);

        public static readonly TerminalTheme Default = new TerminalTheme();

        /// <summary>Interfejs procesora kwantowego (komora 07): głęboki fiolet, złoto i cyjan.</summary>
        public static readonly TerminalTheme QuantumCore = new TerminalTheme
        {
            Title = "Q-CORE // PROCESOR KWANTOWY · 2 KUBITY · T = 12 mK",
            Background = new Color(0.025f, 0.012f, 0.045f),
            Text = new Color(0.86f, 0.82f, 1f),
            Accent = new Color(1f, 0.8f, 0.38f),
            Dim = new Color(0.52f, 0.4f, 0.78f),
            BarBg = new Color(0.09f, 0.05f, 0.15f),
            Warning = new Color(1f, 0.45f, 0.38f),
            Oracle = new Color(0.45f, 0.92f, 1f),
            ButtonNormal = new Color(0.11f, 0.05f, 0.18f),
            ButtonHighlighted = new Color(0.3f, 0.17f, 0.45f),
            ButtonPressed = new Color(0.75f, 0.58f, 0.25f),
            ButtonDisabled = new Color(0.06f, 0.04f, 0.08f),
        };
    }

    internal static class CircuitTerminalBuilder
    {
        private const int PaletteSize = 6;

        private static void ThemeButton(Button button, TMP_Text label, TerminalTheme th)
        {
            var colors = button.colors;
            colors.normalColor = th.ButtonNormal;
            colors.highlightedColor = th.ButtonHighlighted;
            colors.selectedColor = th.ButtonHighlighted;
            colors.pressedColor = th.ButtonPressed;
            colors.disabledColor = th.ButtonDisabled;
            button.colors = colors;
            label.color = th.Accent;
        }

        internal static CircuitTerminalUI Build(Transform computer, ExperimentController experiment, TMP_FontAsset font, TerminalTheme theme = null)
        {
            var th = theme ?? TerminalTheme.Default;
            ExperimentDefinition def = experiment.Definition;
            int wires = Mathf.Clamp(def.qubitCount, 1, 2);
            int columns = Mathf.Clamp(def.maxGates, 1, 5);
            int outcomes = 1 << wires;

            var go = new GameObject("CircuitTerminalCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(computer, false);
            rt.localPosition = new Vector3(0, 1.12f, -0.122f);
            rt.localRotation = Quaternion.Euler(0, 180f, 0);
            rt.localScale = Vector3.one * 0.0007f;
            rt.sizeDelta = new Vector2(1280, 782);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var bg = UiImage("Background", rt, 0, 0, 1280, 782, th.Background);
            bg.raycastTarget = true;

            // Nagłówek
            UiText("HeaderLeft", rt, 32, 14, 600, 36, 22, th.Dim, TextAlignmentOptions.TopLeft, font, th.Title);
            var headerRight = UiText("HeaderRight", rt, 640, 14, 400, 36, 22, th.Dim, TextAlignmentOptions.TopRight, font);
            var (exitButton, exitLabel) = ExitButton(rt, font);
            ThemeButton(exitButton, exitLabel, th);
            UiImage("HeaderLine", rt, 32, 52, 1216, 2, th.Dim);

            // Opis / komunikaty
            float bodyHeight = wires == 1 ? 170 : 150;
            var body = UiText("Body", rt, 32, 64, 1216, bodyHeight, 22, th.Text, TextAlignmentOptions.TopLeft, font);
            body.lineSpacing = 4;
            body.enableAutoSizing = true; // długie komunikaty zmniejszają się zamiast nachodzić na obwód
            body.fontSizeMin = 15;
            body.fontSizeMax = 22;

            // Siatka obwodu
            float[] wireY = wires == 1 ? new[] { 300f } : new[] { 262f, 342f };
            float slotH = wires == 1 ? 90 : 64;
            const float slotW = 90, colX0 = 210, colStep = 130;

            var controlLines = new GameObject[wires > 1 ? columns : 0];
            for (int c = 0; c < controlLines.Length; c++)
            {
                // Pionowa linia CX między kubitami – pod przyciskami, widoczna w przerwie między nimi.
                float x = colX0 + c * colStep + slotW / 2f - 2;
                var line = UiImage($"ControlLine{c}", rt, x, wireY[0], 4, wireY[1] - wireY[0], th.Accent);
                controlLines[c] = line.gameObject;
                line.gameObject.SetActive(false);
            }

            var slotButtons = new Button[wires * columns];
            var slotLabels = new TextMeshProUGUI[wires * columns];
            for (int w = 0; w < wires; w++)
            {
                float y = wireY[w];
                UiText($"Qubit{w}Label", rt, 32, y - 28, 150, 56, 32, th.Text, TextAlignmentOptions.Left, font, $"q{w} |0⟩");
                var wire = UiImage($"Wire{w}", rt, 180, y - 1, 680, 3, th.Dim);
                wire.transform.SetSiblingIndex(1); // za liniami CX i przyciskami
                UiText($"Meter{w}", rt, 860, y - 30, 80, 60, 34, th.Accent, TextAlignmentOptions.Center, font, "▶M");

                for (int c = 0; c < columns; c++)
                {
                    var (button, label) = UiButton($"Slot{w}_{c}", rt, colX0 + c * colStep, y - slotH / 2f, slotW, slotH, font, startActive: true);
                    label.fontSize = wires == 1 ? 46 : 38;
                    label.text = "·";
                    ThemeButton(button, label, th);
                    slotButtons[w * columns + c] = button;
                    slotLabels[w * columns + c] = label;
                }
            }

            float labelsY = wireY[wires - 1] + slotH / 2f + 4;
            var columnLabels = new TextMeshProUGUI[columns];
            for (int c = 0; c < columns; c++)
                columnLabels[c] = UiText($"Step{c}", rt, colX0 + c * colStep - 20, labelsY, slotW + 40, 28, 20, th.Dim, TextAlignmentOptions.Center, font);

            var lockText = UiText("Lock", rt, 950, wireY[0] - 30, 298, 70, 24, th.Accent, TextAlignmentOptions.TopRight, font);

            // Przełącznik funkcji f w podglądzie – tylko dla obwodów z orakulum.
            Button oracleButton = null;
            TextMeshProUGUI oracleLabel = null;
            if (def.HasOracle)
            {
                (oracleButton, oracleLabel) = UiButton("OracleButton", rt, 950, wireY[0] + 46, 298, 44, font, startActive: true);
                oracleLabel.fontSize = 18;
                ThemeButton(oracleButton, oracleLabel, th);
            }

            // Paleta
            float paletteY = wires == 1 ? 400 : 418;
            var paletteButtons = new Button[PaletteSize];
            var paletteLabels = new TextMeshProUGUI[PaletteSize];
            for (int i = 0; i < PaletteSize; i++)
            {
                var (button, label) = UiButton($"Gate{i}", rt, 32 + i * 120, paletteY, 112, 60, font, startActive: true);
                label.fontSize = wires == 1 ? 38 : 24;
                ThemeButton(button, label, th);
                paletteButtons[i] = button;
                paletteLabels[i] = label;
            }
            var legend = UiText("Legend", rt, 770, paletteY - 6, 478, 80, 18, th.Text, TextAlignmentOptions.TopLeft, font);

            // Stan na wyjściu i paski
            float stateY = wires == 1 ? 490 : 492;
            UiText("StateLabel", rt, 32, stateY, 560, 28, 20, th.Dim, TextAlignmentOptions.TopLeft, font, "STAN NA WYJŚCIU OBWODU (przed pomiarem)");
            var stateText = UiText("StateText", rt, 32, stateY + 26, 840, wires == 1 ? 60 : 44, wires == 1 ? 28 : 26, th.Accent, TextAlignmentOptions.TopLeft, font);
            TextMeshProUGUI entanglement = wires == 2
                ? UiText("Entanglement", rt, 560, stateY, 310, 28, 22, th.Accent, TextAlignmentOptions.TopRight, font)
                : null;

            var barFills = new RectTransform[outcomes];
            var barPercents = new TextMeshProUGUI[outcomes];
            float barsY = wires == 1 ? stateY + 92 : stateY + 74;
            float rowH = wires == 1 ? 36 : 22;
            for (int k = 0; k < outcomes; k++)
            {
                float y = barsY + k * rowH;
                string name = wires == 1 ? k.ToString() : ((k >> 1) & 1).ToString() + (k & 1).ToString();
                float fontSize = wires == 1 ? 24 : 18;
                UiText($"P{name}Label", rt, 32, y, 100, rowH, fontSize, th.Text, TextAlignmentOptions.Left, font, $"P({name})");
                barFills[k] = UiBar($"Bar{name}", rt, 130, y + rowH * 0.15f, 440, rowH * 0.7f);
                barFills[k].GetComponent<Image>().color = th.Accent;
                barFills[k].parent.GetComponent<Image>().color = th.BarBg;
                barPercents[k] = UiText($"P{name}Percent", rt, 585, y, 140, rowH, fontSize, th.Text, TextAlignmentOptions.Left, font);
            }

            // Wyniki serii
            UiText("ResultsLabel", rt, 880, stateY, 368, 28, 20, th.Dim, TextAlignmentOptions.Top, font, "WYNIKI POMIARÓW");
            UiImage("ResultsFrame", rt, 880, stateY + 30, 368, 128, th.BarBg);
            var results = UiText("Results", rt, 880, stateY + 30, 368, 128, 64, th.Accent, TextAlignmentOptions.Center, font);

            // Przyciski
            var (run, runLabel) = UiButton("RunButton", rt, 32, 668, 590, 58, font, startActive: true);
            var (clear, clearLabel) = UiButton("ClearButton", rt, 658, 668, 590, 58, font, startActive: true);
            clearLabel.text = "[ WYCZYŚĆ OBWÓD ]";
            ThemeButton(run, runLabel, th);
            ThemeButton(clear, clearLabel, th);

            var footer = UiText("Footer", rt, 32, 740, 1216, 30, 18, th.Dim, TextAlignmentOptions.Center, font);
            AddScanlines(rt);

            var audio = AddAudio(go, null, loop: false, volume: 0.7f, spatial: 1f, minDistance: 0.6f, maxDistance: 6f);

            var ui = go.AddComponent<CircuitTerminalUI>();
            SetRef(ui, "experiment", experiment);
            SetRef(ui, "canvas", canvas);
            SetRef(ui, "canvasGroup", go.GetComponent<CanvasGroup>());
            SetRef(ui, "headerRight", headerRight);
            SetRef(ui, "body", body);
            SetRef(ui, "stateText", stateText);
            SetRef(ui, "entanglementText", entanglement);
            SetRef(ui, "resultsText", results);
            SetRef(ui, "lockText", lockText);
            SetRef(ui, "legend", legend);
            SetRef(ui, "footer", footer);
            SetRefArray(ui, "slotButtons", slotButtons);
            SetRefArray(ui, "slotLabels", slotLabels);
            SetRefArray(ui, "columnLabels", columnLabels);
            SetRefArray(ui, "controlLines", controlLines);
            SetRefArray(ui, "paletteButtons", paletteButtons);
            SetRefArray(ui, "paletteLabels", paletteLabels);
            SetRefArray(ui, "barFills", barFills);
            SetRefArray(ui, "barPercents", barPercents);
            SetRef(ui, "runButton", run);
            SetRef(ui, "runLabel", runLabel);
            SetRef(ui, "clearButton", clear);
            SetRef(ui, "oracleButton", oracleButton);
            SetRef(ui, "oracleLabel", oracleLabel);
            SetRef(ui, "audioSource", audio);
            SetRef(ui, "typeClip", Clip("ui_type"));
            SetRef(ui, "beepClip", Clip("ui_beep"));
            SetRef(ui, "confirmClip", Clip("ui_confirm"));
            SetRef(ui, "measureClip", Clip("sfx_measure_drone"));
            SetRef(ui, "successClip", Clip("sfx_result_success"));
            SetRef(ui, "failClip", Clip("sfx_result_fail"));

            // Kolory używane w czasie gry (etykiety slotów, komunikaty)
            var uiSo = new UnityEditor.SerializedObject(ui);
            uiSo.FindProperty("accent").colorValue = th.Accent;
            uiSo.FindProperty("warning").colorValue = th.Warning;
            uiSo.FindProperty("dim").colorValue = th.Dim;
            uiSo.FindProperty("oracleColor").colorValue = th.Oracle;
            uiSo.ApplyModifiedPropertiesWithoutUndo();
            return ui;
        }
    }
}
