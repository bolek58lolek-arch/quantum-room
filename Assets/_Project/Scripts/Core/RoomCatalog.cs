using UnityEngine;

namespace QuantumRoom
{
    /// <summary>Lista komór gry (kolejność = kolejność rozgrywki) i zapis ukończonych komór.</summary>
    public static class RoomCatalog
    {
        public readonly struct Room
        {
            public string Scene { get; }
            public string Title { get; }

            public Room(string scene, string title)
            {
                Scene = scene;
                Title = title;
            }
        }

        public static readonly Room[] Rooms =
        {
            new Room("Lab01", "01  Superpozycja"),
            new Room("Lab02", "02  Bramka X"),
            new Room("Lab03", "03  Interferencja"),
            new Room("Lab04", "04  Rozkład"),
            new Room("Lab05", "05  Faza"),
            new Room("Lab06", "06  Splątanie"),
            new Room("Lab07", "07  Orakulum"),
        };

        private const string CompletedKeyPrefix = "progress.completed.";

        public static bool IsCompleted(string scene) => PlayerPrefs.GetInt(CompletedKeyPrefix + scene, 0) == 1;

        public static void MarkCompleted(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return;
            PlayerPrefs.SetInt(CompletedKeyPrefix + scene, 1);
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            foreach (var room in Rooms)
            {
                PlayerPrefs.DeleteKey(CompletedKeyPrefix + room.Scene);
                PlayerPrefs.DeleteKey(BestTimeKeyPrefix + room.Scene);
                PlayerPrefs.DeleteKey(NoteKeyPrefix + room.Scene);
            }
            PlayerPrefs.Save();
        }

        /// <summary>Numer komory ("03") i nazwa ("Interferencja") dla sceny; false, jeśli scena nie jest komorą.</summary>
        public static bool TryGetLabels(string scene, out string number, out string name)
        {
            foreach (var room in Rooms)
            {
                if (room.Scene != scene) continue;
                string title = room.Title.Trim();
                int space = title.IndexOf(' ');
                number = space > 0 ? title.Substring(0, space) : title;
                name = space > 0 ? title.Substring(space).Trim() : string.Empty;
                return true;
            }
            number = name = string.Empty;
            return false;
        }

        // ───────────── Rekordy czasu ─────────────

        private const string BestTimeKeyPrefix = "progress.besttime.";

        /// <summary>Najlepszy czas ukończenia komory w sekundach; 0 = brak rekordu.</summary>
        public static float GetBestTime(string scene) => PlayerPrefs.GetFloat(BestTimeKeyPrefix + scene, 0f);

        /// <summary>Zapisuje czas, jeśli jest lepszy od rekordu. Zwraca true dla nowego rekordu.</summary>
        public static bool SubmitTime(string scene, float seconds)
        {
            if (string.IsNullOrEmpty(scene) || seconds <= 0f) return false;
            float best = GetBestTime(scene);
            if (best > 0f && seconds >= best) return false;
            PlayerPrefs.SetFloat(BestTimeKeyPrefix + scene, seconds);
            PlayerPrefs.Save();
            return true;
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }

        // ───────────── Notatki ─────────────

        private const string NoteKeyPrefix = "progress.note.";

        public static bool IsNoteFound(string scene) => PlayerPrefs.GetInt(NoteKeyPrefix + scene, 0) == 1;

        public static void MarkNoteFound(string scene)
        {
            if (string.IsNullOrEmpty(scene) || IsNoteFound(scene)) return;
            PlayerPrefs.SetInt(NoteKeyPrefix + scene, 1);
            PlayerPrefs.Save();
        }

        public static int NotesFoundCount()
        {
            int count = 0;
            foreach (var room in Rooms) if (IsNoteFound(room.Scene)) count++;
            return count;
        }
    }
}
