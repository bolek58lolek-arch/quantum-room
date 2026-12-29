using QuantumRoom.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Tablica „Macierz bramki X” albo „… H” na ścianie zachodniej: po lewej wyjaśnienie mnożenia macierzy przez kolumnę
    /// amplitud, po prawej zadania. Pola wyniku i przycisk SPRAWDŹ to fizyczne płytki używane klawiszem [E].
    /// </summary>
    internal static class MatrixPuzzleBuilder
    {
        // Ekran 1600 × 960 px → 2,0 × 1,2 m
        private const float CanvasW = 1600f, CanvasH = 960f, Scale = 0.00125f;
        private const string RowTop = "#FFB347", RowBottom = "#7FD4FF"; // kolory wierszy macierzy

        /// <summary>Treść tablicy dla jednej bramki; szerokości kolumn równania w pikselach ekranu.</summary>
        private sealed class Board
        {
            public string Explanation;
            public string[] Rows;
            public float RowFont = 52f, MatrixWidth = 188f, InputWidth = 162f, AnswerWidth = 252f;
            /// <summary>Zadania, liczby do wyboru i wniosek; null = wartości domyślne MatrixPuzzle (bramka X).</summary>
            public Vector2[] Inputs;
            public float[] Choices;
            public string Conclusion;
        }

        private const float S = 0.70710678f; // 1/√2

        private static Board BoardFor(MatrixGate gate) => gate == MatrixGate.H
            ? new Board
            {
                Explanation = ExplanationH,
                Rows = new[] { "0,71  0,71", "0,71 −0,71" },
                RowFont = 42f, MatrixWidth = 276f, InputWidth = 164f, AnswerWidth = 180f,
                // |1⟩, |+⟩ i |−⟩: superpozycja z minusem, a potem dwa przykłady interferencji
                Inputs = new[] { new Vector2(0f, 1f), new Vector2(S, S), new Vector2(S, -S) },
                Choices = new[] { 0f, 1f, S, -S, 0.5f, -1f },
                Conclusion = "Składniki raz się dodają, raz znoszą:\nto interferencja.\nDrugie H cofa działanie pierwszego.",
            }
            : new Board { Explanation = ExplanationX, Rows = new[] { "0  1", "1  0" } };

        private const string ExplanationH =
            "Liczymy jak w komorze 02:\n" +
            "WIERSZ × KOLUMNA, góra to |0⟩, dół to |1⟩.\n\n" +
            "W macierzy H stoi liczba 1/√2 ≈ 0,71.\n" +
            "Jej kwadrat to 1/2, czyli 50% szans.\n\n" +
            "Przykład: bramka H działa na |0⟩\n" +
            "<size=34><color=" + RowTop + ">⎡0,71  0,71⎤</color> ⎡1⎤   <color=" + RowTop + ">⎡0,71·1 + 0,71·0⎤</color>\n" +
            "<color=" + RowBottom + ">⎣0,71 −0,71⎦</color>·⎣0⎦ = <color=" + RowBottom + ">⎣0,71·1 − 0,71·0⎦</color></size>\n" +
            "Wynik: 0,71 na górze i 0,71 na dole.\n" +
            "To superpozycja: 0 i 1 mają po 50% szans.\n\n" +
            "Minus w dolnym wierszu jest ważny:\n" +
            "składniki mogą się dodać albo znieść.\n" +
            "Przyda się: 0,71 · 0,71 ≈ 0,5.";

        private const string ExplanationX =
            "Stan kubitu to dwie amplitudy w kolumnie:\n" +
            "górna stoi przy |0⟩, dolna przy |1⟩.\n" +
            "Bramka to macierz, czyli tabela liczb.\n\n" +
            "Nowy stan liczymy: WIERSZ × KOLUMNA.\n" +
            "<size=36><color=" + RowTop + ">⎡a b⎤</color> ⎡α⎤   <color=" + RowTop + ">⎡a·α + b·β⎤</color>\n" +
            "<color=" + RowBottom + ">⎣c d⎦</color>·⎣β⎦ = <color=" + RowBottom + ">⎣c·α + d·β⎦</color></size>\n\n" +
            "Przykład: bramka X działa na |1⟩\n" +
            "<size=36><color=" + RowTop + ">⎡0 1⎤</color> ⎡0⎤   <color=" + RowTop + ">⎡0·0 + 1·1⎤</color>   ⎡1⎤\n" +
            "<color=" + RowBottom + ">⎣1 0⎦</color>·⎣1⎦ = <color=" + RowBottom + ">⎣1·0 + 0·1⎦</color> = ⎣0⎦</size>\n" +
            "Wynik: 1 na górze, 0 na dole, czyli |0⟩.\n\n" +
            "Szansa wyniku to amplituda do kwadratu:\n" +
            "0,6² = 36%, 0,8² = 64%.";

        internal static void Build(MatrixGate gate, Materials m, TMP_FontAsset font, TileStation station)
        {
            var board = BoardFor(gate);

            // Lokalne osie: x w prawo i y w górę (z punktu widzenia gracza), −z w stronę pokoju.
            var root = new GameObject("MatrixPuzzle").transform;
            root.position = new Vector3(-Width / 2f, 1.55f, 1.68f);
            root.rotation = Quaternion.Euler(0, -90f, 0);

            Box("Matrix_Housing", root, new Vector3(0, 0, -0.025f),
                new Vector3(CanvasW * Scale + 0.06f, CanvasH * Scale + 0.06f, 0.05f), m.Plastic, 0.6f);
            PropModels.ScreenFrame(root, new Vector3(0, 0, -0.025f), new Vector2(CanvasW * Scale + 0.07f, CanvasH * Scale + 0.07f), -1f, Height - root.position.y, m);

            var canvasGo = new GameObject("MatrixCanvas", typeof(RectTransform), typeof(Canvas));
            var canvas = (RectTransform)canvasGo.transform;
            canvas.SetParent(root, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            canvas.sizeDelta = new Vector2(CanvasW, CanvasH);
            canvas.localPosition = new Vector3(0, 0, -0.054f);
            canvas.localScale = Vector3.one * Scale;

            UiImage("Background", canvas, 0, 0, CanvasW, CanvasH, TermBackground);
            UiText("Header", canvas, 32, 20, 1536, 54, 40, TermDim, TextAlignmentOptions.TopLeft, font, $"MACIERZ BRAMKI {gate}");
            UiImage("HeaderLine", canvas, 32, 80, 1536, 2, TermDim);
            UiImage("Divider", canvas, 806, 100, 2, 828, TermDim);

            UiText("ExplanationTitle", canvas, 32, 104, 750, 46, 32, TermAccent, TextAlignmentOptions.TopLeft, font, "JAK DZIAŁA MACIERZ");
            UiText("Explanation", canvas, 32, 160, 760, 780, 30, TermText, TextAlignmentOptions.TopLeft, font, board.Explanation);

            var title = UiText("TaskTitle", canvas, 836, 104, 732, 46, 32, TermAccent, TextAlignmentOptions.TopLeft, font);
            var task = UiText("Task", canvas, 836, 160, 732, 90, 30, TermText, TextAlignmentOptions.TopLeft, font);

            // Równanie: bramka · wejście = [pole; pole]
            const float rowY0 = 290f, rowStep = 130f, rowH = 110f;
            // Kolejne kolumny równania od lewej: macierz · wejście = wynik
            const float matrixX = 846f;
            float inputX = matrixX + board.MatrixWidth + 46f;
            float answerX = inputX + board.InputWidth + 62f;
            Color[] rowColors = { Hex(RowTop), Hex(RowBottom) };
            var inputs = new Object[2];
            for (int r = 0; r < 2; r++)
            {
                float y = rowY0 + r * rowStep;
                UiText($"Matrix_Row{r}", canvas, matrixX + 4, y, board.MatrixWidth - 8, rowH, board.RowFont, rowColors[r], TextAlignmentOptions.Center, font, board.Rows[r]);
                inputs[r] = UiText($"Input{r}", canvas, inputX + 6, y, board.InputWidth - 12, rowH, board.RowFont, TermText, TextAlignmentOptions.Center, font);
            }
            const float bracketY = rowY0 - 10f, bracketH = rowStep + rowH + 20f;
            Brackets(canvas, matrixX, bracketY, board.MatrixWidth, bracketH);
            UiText("Times", canvas, inputX - 44, bracketY, 40, bracketH, 52, TermDim, TextAlignmentOptions.Center, font, "·");
            Brackets(canvas, inputX, bracketY, board.InputWidth, bracketH);
            UiText("Equals", canvas, answerX - 58, bracketY, 50, bracketH, 52, TermDim, TextAlignmentOptions.Center, font, "=");
            Brackets(canvas, answerX, bracketY, board.AnswerWidth, bracketH);

            var feedback = UiText("Feedback", canvas, 836, 690, 732, 240, 30, TermText, TextAlignmentOptions.TopLeft, font);
            AddScanlines(canvas);

            var puzzle = root.gameObject.AddComponent<MatrixPuzzle>();
            ConfigureTasks(puzzle, gate, board);
            var dark = Materials.Get("M_ConsoleDark", new Color(0.08f, 0.09f, 0.1f), 0.5f, metallic: 0.3f);
            var answers = new Object[]
            {
                Control(root, puzzle, "Answer_Top", answerX + 16, rowY0, board.AnswerWidth - 32, rowH, dark, "?", TermText, font, MatrixPuzzleControl.ControlKind.TopAnswer),
                Control(root, puzzle, "Answer_Bottom", answerX + 16, rowY0 + rowStep, board.AnswerWidth - 32, rowH, dark, "?", TermText, font, MatrixPuzzleControl.ControlKind.BottomAnswer),
            };
            Control(root, puzzle, "Submit", 1240, 580, 316, 84, dark, "SPRAWDŹ", TermAccent, font, MatrixPuzzleControl.ControlKind.Submit);

            SetRef(puzzle, "titleText", title);
            SetRef(puzzle, "taskText", task);
            SetRefArray(puzzle, "inputTexts", inputs);
            SetRefArray(puzzle, "answerTexts", answers);
            SetRef(puzzle, "feedbackText", feedback);

            var audio = AddAudio(root.gameObject, null, loop: false, volume: 0.8f, spatial: 1f, minDistance: 0.8f, maxDistance: 9f);
            SetRef(puzzle, "audioSource", audio);
            SetRef(puzzle, "changeClip", Clip("ui_beep"));
            SetRef(puzzle, "correctClip", Clip("ui_confirm"));
            SetRef(puzzle, "wrongClip", Clip("sfx_door_denied"));
            SetRef(puzzle, "solvedClip", Clip("sfx_result_success"));

            var light = new GameObject("MatrixLight").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = new Vector3(0, -0.1f, -0.6f);
            light.type = LightType.Point;
            light.color = TermAccent;
            light.intensity = 0.6f;
            light.range = 2.5f;
            light.shadows = LightShadows.None;

            // Pomiar na stanowisku rusza dopiero po rozwiązaniu zadań.
            if (station != null) SetRef(station, "prerequisite", puzzle);
        }

        private static void ConfigureTasks(MatrixPuzzle puzzle, MatrixGate gate, Board board)
        {
            var so = new SerializedObject(puzzle);
            so.FindProperty("gate").enumValueIndex = (int)gate;
            if (board.Inputs != null)
            {
                var inputs = so.FindProperty("inputs");
                inputs.arraySize = board.Inputs.Length;
                for (int i = 0; i < board.Inputs.Length; i++) inputs.GetArrayElementAtIndex(i).vector2Value = board.Inputs[i];
            }
            if (board.Choices != null)
            {
                var choices = so.FindProperty("choices");
                choices.arraySize = board.Choices.Length;
                for (int i = 0; i < board.Choices.Length; i++) choices.GetArrayElementAtIndex(i).floatValue = board.Choices[i];
            }
            if (board.Conclusion != null) so.FindProperty("conclusion").stringValue = board.Conclusion;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Płytka z napisem wystająca z ekranu; położenie w pikselach ekranu (od lewego górnego rogu).</summary>
        private static TextMeshPro Control(Transform root, MatrixPuzzle puzzle, string name, float x, float y, float w, float h,
            Material material, string label, Color color, TMP_FontAsset font, MatrixPuzzleControl.ControlKind kind)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3((x + w / 2f - CanvasW / 2f) * Scale, (CanvasH / 2f - y - h / 2f) * Scale, -0.065f);

            var size = new Vector2(w * Scale, h * Scale);
            Box("Plate", go.transform, Vector3.zero, new Vector3(size.x, size.y, 0.03f), material); // collider płytki łapie promień interakcji
            var text = LabPropsBuilder.WorldText("Label", go.transform, new Vector3(0, 0, -0.018f), Quaternion.identity,
                new Vector2(size.x * 0.85f, size.y * 0.7f), label, color, font, FontStyles.Bold);

            var control = go.AddComponent<MatrixPuzzleControl>();
            SetRef(control, "puzzle", puzzle);
            var so = new SerializedObject(control);
            so.FindProperty("kind").enumValueIndex = (int)kind;
            so.ApplyModifiedPropertiesWithoutUndo();
            return text;
        }

        private static void Brackets(Transform canvas, float x, float y, float w, float h)
        {
            const float line = 4f, lip = 14f;
            foreach (bool left in new[] { true, false })
            {
                float side = left ? x : x + w - line;
                float lipX = left ? x : x + w - lip;
                UiImage("Bracket", canvas, side, y, line, h, TermDim);
                UiImage("Bracket_Top", canvas, lipX, y, lip, line, TermDim);
                UiImage("Bracket_Bottom", canvas, lipX, y + h - line, lip, line, TermDim);
            }
        }

        private static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.white;
    }
}
