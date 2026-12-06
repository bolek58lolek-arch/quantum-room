using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumRoom.UI
{
    /// <summary>Ekran końca prototypu: wygaszenie do czerni i komunikat.</summary>
    public sealed class EndScreenUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text text;
        [SerializeField] private float fadeDuration = 2.5f;
        [SerializeField] private float charsPerSecond = 40f;

        [TextArea(4, 10)]
        [SerializeField] private string message =
            "EKSPERYMENT 01 ZAKOŃCZONY\n\n" +
            "Superpozycja: przed pomiarem kubit opisują obie amplitudy naraz.\n" +
            "Pomiar daje jeden wynik i niszczy superpozycję.\n\n" +
            "<size=60%>[Esc] menu główne</size>";

        [Header("Następna komora")]
        [Tooltip("Jeśli ustawione – po komunikacie gra sama ładuje tę scenę (zamiast czekać na Esc).")]
        [SerializeField] private string nextScene;
        [SerializeField] private float advanceDelay = 2.5f;

        private bool _finished;

        public bool IsShown { get; private set; }

        private void Awake()
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            text.text = string.Empty;
        }

        public void Show()
        {
            if (IsShown) return;
            IsShown = true;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            RoomCatalog.MarkCompleted(scene);
            _summary = BuildSummary(scene);
            StartCoroutine(Sequence());
        }

        private string _summary = string.Empty;

        /// <summary>Podsumowanie komory: czas, liczba prób, notatka i rekord.</summary>
        private static string BuildSummary(string scene)
        {
            float time = Time.timeSinceLevelLoad;
            float previousBest = RoomCatalog.GetBestTime(scene);
            bool record = RoomCatalog.SubmitTime(scene, time);

            var experiment = FindAnyObjectByType<Gameplay.ExperimentController>();
            int attempts = experiment != null ? experiment.Attempts : 0;
            bool note = RoomCatalog.IsNoteFound(scene);

            string line = $"CZAS  {RoomCatalog.FormatTime(time)}";
            if (attempts > 0) line += $"   ·   PRÓBY  {attempts}";
            line += note ? "   ·   NOTATKA  ZNALEZIONA" : "   ·   <color=#7A8C80>NOTATKA  NIE ZNALEZIONA</color>";

            string extra;
            if (record && previousBest > 0f) extra = $"<color=#FFD36B>NOWY REKORD</color>  (poprzedni {RoomCatalog.FormatTime(previousBest)})";
            else if (record) extra = "<color=#FFD36B>PIERWSZE UKOŃCZENIE</color>";
            else extra = $"REKORD  {RoomCatalog.FormatTime(previousBest)}";

            return $"<size=60%>{line}\n{extra}\nNOTATKI UCZESTNIKÓW  {RoomCatalog.NotesFoundCount()}/{RoomCatalog.Rooms.Length}</size>";
        }

        /// <summary>Wstawia podsumowanie przed ostatnią linią „&lt;size=60%&gt;…” (przejście / Esc), a jeśli jej nie ma – na końcu.</summary>
        private static string InsertSummary(string message, string summary)
        {
            if (string.IsNullOrEmpty(summary)) return message;
            const string footer = "\n\n<size=60%>";
            int index = message.LastIndexOf(footer, System.StringComparison.Ordinal);
            return index >= 0
                ? message.Substring(0, index) + "\n\n" + summary + message.Substring(index)
                : message + "\n\n" + summary;
        }

        private IEnumerator Sequence()
        {
            group.blocksRaycasts = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / fadeDuration)
            {
                group.alpha = t;
                yield return null;
            }
            group.alpha = 1f;

            bool hasNext = !string.IsNullOrEmpty(nextScene);
            bool canAdvance = hasNext && Application.CanStreamedLevelBeLoaded(nextScene);
            string fullText = InsertSummary(message, _summary);
            if (hasNext && !canAdvance)
            {
                // Następna komora nie jest w buildzie – nie zostawiamy gracza z napisem „przechodzenie…”.
                Debug.LogWarning($"Quantum Room: scena {nextScene} nie jest zbudowana / nie ma jej w Build Settings. " +
                                 "Użyj: Quantum Room → Zbuduj wszystko.");
                fullText += $"\n\n<size=60%><color=#FFB347>Komora {nextScene} nie jest zbudowana.</color>   [Esc] menu główne</size>";
            }

            text.text = fullText;
            text.maxVisibleCharacters = 0;
            text.ForceMeshUpdate();
            int total = text.textInfo.characterCount;
            for (float shown = 0f; shown < total; shown += charsPerSecond * Time.deltaTime)
            {
                text.maxVisibleCharacters = (int)shown;
                yield return null;
            }
            text.maxVisibleCharacters = int.MaxValue;

            if (canAdvance)
            {
                yield return new WaitForSeconds(advanceDelay);
                SceneFlow.Load(nextScene);
                yield break;
            }
            _finished = true;
        }

        private void Update()
        {
            if (_finished && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                _finished = false;
                SceneFlow.LoadMainMenu();
            }
        }
    }
}
