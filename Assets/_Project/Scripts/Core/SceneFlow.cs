using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumRoom
{
    /// <summary>Globalny stan gry (pauza) – czytany m.in. przez blokadę kursora.</summary>
    public static class GameState
    {
        public static bool IsPaused { get; set; }
    }

    /// <summary>Przejścia między scenami i wyjście z gry.</summary>
    public static class SceneFlow
    {
        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "Lab01";

        public static void LoadGame() => Load(GameScene);

        /// <summary>Wraca do menu; jeśli menu nie ma w buildzie – zamyka grę.</summary>
        public static void LoadMainMenu()
        {
            if (Application.CanStreamedLevelBeLoaded(MainMenuScene)) Load(MainMenuScene);
            else Quit();
        }

        public static void Quit()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public static void Load(string scene)
        {
            GameSettings.Save();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameState.IsPaused = false;
            SceneManager.LoadScene(scene);
        }
    }
}
