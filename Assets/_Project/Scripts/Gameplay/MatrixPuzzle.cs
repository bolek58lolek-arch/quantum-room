using System;
using System.Collections;
using System.Globalization;
using QuantumRoom.Quantum;
using TMPro;
using UnityEngine;

namespace QuantumRoom.Gameplay
{
    /// <summary>Bramka omawiana na tablicy.</summary>
    public enum MatrixGate { X, H }

    /// <summary>
    /// Tablica „Macierz bramki …”: gracz oblicza stan po działaniu bramki. Ustawia dwie amplitudy wyniku [E]
    /// i zatwierdza przyciskiem. Po rozwiązaniu wszystkich zadań odblokowuje pomiar na stanowisku.
    /// </summary>
    public sealed class MatrixPuzzle : MonoBehaviour
    {
        [SerializeField] private MatrixGate gate = MatrixGate.X;
        [Tooltip("Stany wejściowe kolejnych zadań: x = amplituda |0⟩, y = amplituda |1⟩ (x² + y² = 1).")]
        [SerializeField] private Vector2[] inputs =
        {
            new Vector2(1f, 0f), new Vector2(0.6f, 0.8f), new Vector2(0.8f, -0.6f),
        };
        [Tooltip("Liczby, które można ustawić w polach wyniku (kolejne naciśnięcia E).")]
        [SerializeField] private float[] choices = { 0f, 1f, 0.6f, 0.8f, -0.6f, -0.8f };

        [Tooltip("Wniosek pokazywany po rozwiązaniu ostatniego zadania.")]
        [SerializeField, TextArea] private string conclusion = "X zamienia amplitudy miejscami,\na znak minus wędruje razem z liczbą.";

        [Header("Tablica")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text taskText;
        [Tooltip("Kolumna stanu wejściowego: górna i dolna liczba.")]
        [SerializeField] private TMP_Text[] inputTexts;
        [Tooltip("Pola wyniku ustawiane przez gracza: górne i dolne.")]
        [SerializeField] private TMP_Text[] answerTexts;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Dźwięk")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip changeClip;
        [SerializeField] private AudioClip correctClip;
        [SerializeField] private AudioClip wrongClip;
        [SerializeField] private AudioClip solvedClip;

        [Header("Wygląd")]
        [SerializeField] private float nextTaskDelay = 3.5f;
        [SerializeField] private Color normal = new Color(0.72f, 0.95f, 0.8f);
        [SerializeField] private Color accent = new Color(0.45f, 1f, 0.65f);
        [SerializeField] private Color warning = new Color(1f, 0.7f, 0.25f);

        private readonly int[] _selected = { -1, -1 };
        private GateExercise _exercise;
        private int _task;
        private bool _busy;

        /// <summary>Nagłówek tablicy – do niego odsyła komunikat na stanowisku.</summary>
        public string BoardTitle => $"MACIERZ BRAMKI {gate}";
        public bool IsSolved { get; private set; }
        public bool CanUse => isActiveAndEnabled && !_busy && !IsSolved;

        /// <summary>Wszystkie zadania rozwiązane.</summary>
        public event Action Solved;

        private void Start() => ShowTask(0);

        private void ShowTask(int index)
        {
            _task = index;
            _exercise = new GateExercise(gate == MatrixGate.H ? Gates.H : Gates.X, inputs[index].x, inputs[index].y);

            titleText.text = $"ZADANIE {index + 1} / {inputs.Length}";
            taskText.text = $"Kubit jest w stanie {StateLabel(_exercise.Alpha, _exercise.Beta)}.\n" +
                            $"Oblicz jego stan po bramce {gate}.";
            inputTexts[0].text = Num(_exercise.Alpha);
            inputTexts[1].text = Num(_exercise.Beta);
            for (int row = 0; row < 2; row++)
            {
                _selected[row] = -1;
                answerTexts[row].text = "?";
                answerTexts[row].color = normal;
            }
            SetFeedback("Celuj w pole ze znakiem „?” i zmieniaj liczbę [E].\nPotem zatwierdź: SPRAWDŹ.", normal);
        }

        public string AnswerPrompt(int row) =>
            $"Zmień {(row == 0 ? "górną" : "dolną")} liczbę (teraz: {answerTexts[row].text})";

        public void CycleAnswer(int row)
        {
            if (!CanUse) return;
            _selected[row] = (_selected[row] + 1) % choices.Length;
            answerTexts[row].text = Num(choices[_selected[row]]);
            answerTexts[row].color = normal;
            Play(changeClip, 0.5f);
        }

        public void Submit()
        {
            if (!CanUse) return;
            if (_selected[0] < 0 || _selected[1] < 0)
            {
                Play(wrongClip, 0.6f);
                SetFeedback("Najpierw ustaw obie liczby wyniku.", warning);
                return;
            }

            bool top = Check(0), bottom = Check(1);
            if (!top || !bottom)
            {
                Play(wrongClip, 0.6f);
                // Podpowiadamy rachunek tylko dla błędnych wierszy – wynik gracz liczy sam.
                string hint = "Jeszcze nie. Policz:";
                if (!top) hint += "\ngóra: " + RowCalculation(0) + " = ?";
                if (!bottom) hint += "\ndół:  " + RowCalculation(1) + " = ?";
                SetFeedback(hint, warning);
                return;
            }

            StartCoroutine(CompleteTask());
        }

        private bool Check(int row)
        {
            bool correct = _exercise.IsCorrect(row, choices[_selected[row]]);
            answerTexts[row].color = correct ? accent : warning;
            return correct;
        }

        private IEnumerator CompleteTask()
        {
            string result = "Dobrze! Nowy stan: " + StateLabel(_exercise.Expected(0), _exercise.Expected(1));

            if (_task + 1 >= inputs.Length)
            {
                IsSolved = true;
                Play(solvedClip);
                titleText.text = "ZADANIA ROZWIĄZANE";
                SetFeedback(result + $"\n{conclusion}\nPOMIAR ODBLOKOWANY", accent);
                Solved?.Invoke();
                yield break;
            }

            _busy = true;
            Play(correctClip);
            SetFeedback($"{result}\ngóra: {RowCalculation(0)} = {Num(_exercise.Expected(0))}\n" +
                        $"dół:  {RowCalculation(1)} = {Num(_exercise.Expected(1))}", accent);
            yield return new WaitForSeconds(nextTaskDelay);
            _busy = false;
            ShowTask(_task + 1);
        }

        /// <summary>Np. „0·0,8 + 1·(−0,6)”.</summary>
        private string RowCalculation(int row) =>
            $"{Num(_exercise.Element(row, 0))}·{Factor(_exercise.Alpha)} + {Factor(_exercise.Element(row, 1))}·{Factor(_exercise.Beta)}";

        private static string Factor(double x) => x < 0 ? $"({Num(x)})" : Num(x);

        /// <summary>Np. „0,8|0⟩ − 0,6|1⟩”; zerowe składniki i współczynnik 1 są pomijane.</summary>
        private static string StateLabel(double alpha, double beta)
        {
            const double eps = 1e-6;
            string first = Math.Abs(alpha) < eps ? "" : (alpha < 0 ? "−" : "") + Coefficient(alpha) + "|0⟩";
            if (Math.Abs(beta) < eps) return first;
            string sign = first.Length == 0 ? (beta < 0 ? "−" : "") : (beta < 0 ? " − " : " + ");
            return first + sign + Coefficient(beta) + "|1⟩";
        }

        private static string Coefficient(double x) => Math.Abs(Math.Abs(x) - 1) < 1e-6 ? "" : Num(Math.Abs(x));

        private static string Num(double x) =>
            (x < -1e-6 ? "−" : "") + Math.Abs(x).ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');

        private void SetFeedback(string text, Color color)
        {
            feedbackText.text = text;
            feedbackText.color = color;
        }

        private void Play(AudioClip clip, float volume = 1f)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, volume);
        }
    }
}
