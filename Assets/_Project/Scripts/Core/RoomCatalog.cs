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
            foreach (var room in Rooms) PlayerPrefs.DeleteKey(CompletedKeyPrefix + room.Scene);
            PlayerPrefs.Save();
        }
    }
}
