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
    internal static class CircuitTerminalBuilder
    {
        private const int PaletteSize = 6;

        internal static CircuitTerminalUI Build(Transform computer, ExperimentController experiment, TMP_FontAsset font)
        {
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

            var bg = UiImage("Background", rt, 0, 0, 1280, 782, TermBackground);
            bg.raycastTarget = true;

            // Nagłówek
            UiText("HeaderLeft", rt, 32, 14, 760, 36, 22, TermDim, TextAlignmentOptions.TopLeft, font, "Q-LAB // EDYTOR OBWODÓW");
            var headerRight = UiText("HeaderRight", rt, 700, 14, 548, 36, 22, TermDim, TextAlignmentOptions.TopRight, font);
            UiImage("HeaderLine", rt, 32, 52, 1216, 2, TermDim);

            // Opis / komunikaty
            float bodyHeight = wires == 1 ? 170 : 150;
            var body = UiText("Body", rt, 32, 64, 1216, bodyHeight, 22, TermText, TextAlignmentOptions.TopLeft, font);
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
                var line = UiImage($"ControlLine{c}", rt, x, wireY[0], 4, wireY[1] - wireY[0], TermAccent);
                controlLines[c] = line.gameObject;
                line.gameObject.SetActive(false);
            }

            var slotButtons = new Button[wires * columns];
            var slotLabels = new TextMeshProUGUI[wires * columns];
            for (int w = 0; w < wires; w++)
            {
                float y = wireY[w];
                UiText($"Qubit{w}Label", rt, 32, y - 28, 150, 56, 32, TermText, TextAlignmentOptions.Left, font, $"q{w} |0⟩");
                var wire = UiImage($"Wire{w}", rt, 180, y - 1, 680, 3, TermDim);
                wire.transform.SetSiblingIndex(1); // za liniami CX i przyciskami
                UiText($"Meter{w}", rt, 860, y - 30, 80, 60, 34, TermAccent, TextAlignmentOptions.Center, font, "▶M");

                for (int c = 0; c < columns; c++)
                {
                    var (button, label) = UiButton($"Slot{w}_{c}", rt, colX0 + c * colStep, y - slotH / 2f, slotW, slotH, font, startActive: true);
                    label.fontSize = wires == 1 ? 46 : 38;
                    label.text = "·";
                    slotButtons[w * columns + c] = button;
                    slotLabels[w * columns + c] = label;
                }
            }

            float labelsY = wireY[wires - 1] + slotH / 2f + 4;
            var columnLabels = new TextMeshProUGUI[columns];
            for (int c = 0; c < columns; c++)
                columnLabels[c] = UiText($"Step{c}", rt, colX0 + c * colStep - 20, labelsY, slotW + 40, 28, 20, TermDim, TextAlignmentOptions.Center, font);

            var lockText = UiText("Lock", rt, 950, wireY[0] - 30, 298, 70, 24, TermAccent, TextAlignmentOptions.TopRight, font);

            // Przełącznik funkcji f w podglądzie – tylko dla obwodów z orakulum.
            Button oracleButton = null;
            TextMeshProUGUI oracleLabel = null;
            if (def.HasOracle)
            {
                (oracleButton, oracleLabel) = UiButton("OracleButton", rt, 950, wireY[0] + 46, 298, 44, font, startActive: true);
                oracleLabel.fontSize = 18;
            }

            // Paleta
            float paletteY = wires == 1 ? 400 : 418;
            var paletteButtons = new Button[PaletteSize];
            var paletteLabels = new TextMeshProUGUI[PaletteSize];
            for (int i = 0; i < PaletteSize; i++)
            {
                var (button, label) = UiButton($"Gate{i}", rt, 32 + i * 120, paletteY, 112, 60, font, startActive: true);
                label.fontSize = wires == 1 ? 38 : 24;
                paletteButtons[i] = button;
                paletteLabels[i] = label;
            }
            var legend = UiText("Legend", rt, 770, paletteY - 6, 478, 80, 18, TermText, TextAlignmentOptions.TopLeft, font);

            // Stan na wyjściu i paski
            float stateY = wires == 1 ? 490 : 492;
            UiText("StateLabel", rt, 32, stateY, 560, 28, 20, TermDim, TextAlignmentOptions.TopLeft, font, "STAN NA WYJŚCIU OBWODU (przed pomiarem)");
            var stateText = UiText("StateText", rt, 32, stateY + 26, 840, wires == 1 ? 60 : 44, wires == 1 ? 28 : 26, TermAccent, TextAlignmentOptions.TopLeft, font);
            TextMeshProUGUI entanglement = wires == 2
                ? UiText("Entanglement", rt, 560, stateY, 310, 28, 22, TermAccent, TextAlignmentOptions.TopRight, font)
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
                UiText($"P{name}Label", rt, 32, y, 100, rowH, fontSize, TermText, TextAlignmentOptions.Left, font, $"P({name})");
                barFills[k] = UiBar($"Bar{name}", rt, 130, y + rowH * 0.15f, 440, rowH * 0.7f);
                barPercents[k] = UiText($"P{name}Percent", rt, 585, y, 140, rowH, fontSize, TermText, TextAlignmentOptions.Left, font);
            }

            // Wyniki serii
            UiText("ResultsLabel", rt, 880, stateY, 368, 28, 20, TermDim, TextAlignmentOptions.Top, font, "WYNIKI POMIARÓW");
            UiImage("ResultsFrame", rt, 880, stateY + 30, 368, 128, TermBarBg);
            var results = UiText("Results", rt, 880, stateY + 30, 368, 128, 64, TermAccent, TextAlignmentOptions.Center, font);

            // Przyciski
            var (run, runLabel) = UiButton("RunButton", rt, 32, 668, 590, 58, font, startActive: true);
            var (clear, clearLabel) = UiButton("ClearButton", rt, 658, 668, 590, 58, font, startActive: true);
            clearLabel.text = "[ WYCZYŚĆ OBWÓD ]";

            var footer = UiText("Footer", rt, 32, 740, 1216, 30, 18, TermDim, TextAlignmentOptions.Center, font);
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
            return ui;
        }
    }
}
