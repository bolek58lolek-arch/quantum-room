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
    ///
    ///  ┌ nagłówek ───────────────────────────────────────────────┐
    ///  │ opis / komunikaty                                        │
    ///  │ q0 |0⟩ ──[ ]──[ ]──[ ]──[ ]──▶ M        ZAMEK: 1 × 3      │
    ///  │ BRAMKI: [X] [H]      legenda                             │
    ///  │ STAN NA WYJŚCIU + paski P(0)/P(1)      WYNIKI: 1 1 1     │
    ///  │ [ URUCHOM × 3 ]                 [ WYCZYŚĆ ]              │
    ///  └──────────────────────────────────────────────────────────┘
    /// </summary>
    internal static class CircuitTerminalBuilder
    {
        private const int Slots = 4;
        private const int PaletteSize = 4;

        internal static CircuitTerminalUI Build(Transform computer, ExperimentController experiment, TMP_FontAsset font)
        {
            var go = new GameObject("CircuitTerminalCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(computer, false);
            rt.localPosition = new Vector3(0, 1.12f, -0.122f);
            rt.localRotation = Quaternion.Euler(0, 180f, 0);
            rt.localScale = Vector3.one * 0.0007f;
            rt.sizeDelta = new Vector2(1280, 782);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var bg = UiImage("Background", rt, 0, 0, 1280, 782, TermBackground);
            bg.raycastTarget = true;

            // Nagłówek
            UiText("HeaderLeft", rt, 32, 14, 760, 36, 22, TermDim, TextAlignmentOptions.TopLeft, font, "Q-LAB // EDYTOR OBWODÓW");
            var headerRight = UiText("HeaderRight", rt, 700, 14, 548, 36, 22, TermDim, TextAlignmentOptions.TopRight, font);
            UiImage("HeaderLine", rt, 32, 52, 1216, 2, TermDim);

            // Opis / komunikaty
            var body = UiText("Body", rt, 32, 64, 1216, 170, 22, TermText, TextAlignmentOptions.TopLeft, font);
            body.lineSpacing = 4;
            body.enableAutoSizing = true; // długie komunikaty zmniejszają się zamiast nachodzić na obwód
            body.fontSizeMin = 16;
            body.fontSizeMax = 22;

            // Oś czasu kubitu
            const float wireY = 300;
            UiText("QubitLabel", rt, 32, wireY - 30, 150, 60, 34, TermText, TextAlignmentOptions.Left, font, "q0 |0⟩");
            UiImage("Wire", rt, 180, wireY - 1, 720, 3, TermDim);

            var slotButtons = new Button[Slots];
            var slotLabels = new TextMeshProUGUI[Slots];
            var stepLabels = new TextMeshProUGUI[Slots];
            for (int i = 0; i < Slots; i++)
            {
                float x = 210 + i * 150;
                var (button, label) = UiButton($"Slot{i}", rt, x, wireY - 45, 90, 90, font, startActive: true);
                label.fontSize = 48;
                label.text = "·";
                slotButtons[i] = button;
                slotLabels[i] = label;
                stepLabels[i] = UiText($"Step{i}", rt, x - 20, wireY + 50, 130, 30, 22, TermDim, TextAlignmentOptions.Center, font);
            }
            UiText("Meter", rt, 820, wireY - 35, 90, 70, 40, TermAccent, TextAlignmentOptions.Center, font, "▶M");

            var lockText = UiText("Lock", rt, 940, wireY - 30, 308, 60, 26, TermAccent, TextAlignmentOptions.Right, font);

            // Paleta bramek
            const float paletteY = 400;
            UiText("PaletteLabel", rt, 32, paletteY + 10, 160, 50, 24, TermDim, TextAlignmentOptions.Left, font, "BRAMKI:");
            var paletteButtons = new Button[PaletteSize];
            var paletteLabels = new TextMeshProUGUI[PaletteSize];
            for (int i = 0; i < PaletteSize; i++)
            {
                var (button, label) = UiButton($"Gate{i}", rt, 210 + i * 110, paletteY, 90, 70, font, startActive: true);
                label.fontSize = 40;
                paletteButtons[i] = button;
                paletteLabels[i] = label;
            }
            var legend = UiText("Legend", rt, 660, paletteY - 8, 588, 92, 21, TermText, TextAlignmentOptions.TopLeft, font);

            // Stan na wyjściu
            const float stateY = 490;
            UiText("StateLabel", rt, 32, stateY, 600, 28, 20, TermDim, TextAlignmentOptions.TopLeft, font, "STAN NA WYJŚCIU OBWODU (przed pomiarem)");
            var stateText = UiText("StateText", rt, 32, stateY + 26, 840, 60, 28, TermAccent, TextAlignmentOptions.TopLeft, font);

            UiText("P0Label", rt, 32, stateY + 92, 100, 32, 24, TermText, TextAlignmentOptions.Left, font, "P(0)");
            var fill0 = UiBar("Bar0", rt, 130, stateY + 97, 480, 22);
            var pct0 = UiText("P0Percent", rt, 625, stateY + 92, 140, 32, 24, TermText, TextAlignmentOptions.Left, font);
            UiText("P1Label", rt, 32, stateY + 128, 100, 32, 24, TermText, TextAlignmentOptions.Left, font, "P(1)");
            var fill1 = UiBar("Bar1", rt, 130, stateY + 133, 480, 22);
            var pct1 = UiText("P1Percent", rt, 625, stateY + 128, 140, 32, 24, TermText, TextAlignmentOptions.Left, font);

            // Wyniki serii
            UiText("ResultsLabel", rt, 880, stateY, 368, 28, 20, TermDim, TextAlignmentOptions.Top, font, "WYNIKI POMIARÓW");
            UiImage("ResultsFrame", rt, 880, stateY + 30, 368, 120, TermBarBg);
            var results = UiText("Results", rt, 880, stateY + 30, 368, 120, 64, TermAccent, TextAlignmentOptions.Center, font);

            // Przyciski
            var (run, runLabel) = UiButton("RunButton", rt, 32, 656, 590, 66, font, startActive: true);
            var (clear, clearLabel) = UiButton("ClearButton", rt, 658, 656, 590, 66, font, startActive: true);
            clearLabel.text = "[ WYCZYŚĆ OBWÓD ]";

            var footer = UiText("Footer", rt, 32, 738, 1216, 32, 18, TermDim, TextAlignmentOptions.Center, font);
            AddScanlines(rt);

            var audio = AddAudio(go, null, loop: false, volume: 0.7f, spatial: 1f, minDistance: 0.6f, maxDistance: 6f);

            var ui = go.AddComponent<CircuitTerminalUI>();
            SetRef(ui, "experiment", experiment);
            SetRef(ui, "canvas", canvas);
            SetRef(ui, "canvasGroup", go.GetComponent<CanvasGroup>());
            SetRef(ui, "headerRight", headerRight);
            SetRef(ui, "body", body);
            SetRef(ui, "stateText", stateText);
            SetRef(ui, "resultsText", results);
            SetRef(ui, "lockText", lockText);
            SetRef(ui, "legend", legend);
            SetRef(ui, "footer", footer);
            SetRefArray(ui, "slotButtons", slotButtons);
            SetRefArray(ui, "slotLabels", slotLabels);
            SetRefArray(ui, "stepLabels", stepLabels);
            SetRefArray(ui, "paletteButtons", paletteButtons);
            SetRefArray(ui, "paletteLabels", paletteLabels);
            SetRef(ui, "barFill0", fill0);
            SetRef(ui, "barFill1", fill1);
            SetRef(ui, "barPercent0", pct0);
            SetRef(ui, "barPercent1", pct1);
            SetRef(ui, "runButton", run);
            SetRef(ui, "runLabel", runLabel);
            SetRef(ui, "clearButton", clear);
            SetRef(ui, "audioSource", audio);
            SetRef(ui, "typeClip", Clip("ui_type"));
            SetRef(ui, "beepClip", Clip("ui_beep"));
            SetRef(ui, "confirmClip", Clip("ui_confirm"));
            SetRef(ui, "measureClip", Clip("sfx_measure_drone"));
            SetRef(ui, "successClip", Clip("sfx_result_success"));
            SetRef(ui, "failClip", Clip("sfx_result_fail"));
            return ui;
        }
    }
}
