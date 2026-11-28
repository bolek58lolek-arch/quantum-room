using System;
using UnityEngine;

namespace QuantumRoom
{
    /// <summary>
    /// Ustawienia gracza zapisywane w PlayerPrefs. Zmiana wartości od razu wywołuje <see cref="Changed"/>,
    /// więc sterowanie, kamera i dźwięk reagują na żywo (np. w menu pauzy).
    /// </summary>
    public static class GameSettings
    {
        public const float DefaultMouseSensitivity = 0.1f;
        public const float DefaultFieldOfView = 60f;
        public const float DefaultMasterVolume = 0.8f;

        private const string SensitivityKey = "settings.mouseSensitivity";
        private const string InvertYKey = "settings.invertY";
        private const string FovKey = "settings.fov";
        private const string HeadBobKey = "settings.headBob";
        private const string VolumeKey = "settings.masterVolume";

        public static event Action Changed;

        /// <summary>Stopnie na piksel ruchu myszy.</summary>
        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(SensitivityKey, DefaultMouseSensitivity);
            set => SetFloat(SensitivityKey, Mathf.Clamp(value, 0.01f, 1f));
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(InvertYKey, 0) == 1;
            set => SetInt(InvertYKey, value ? 1 : 0);
        }

        /// <summary>Pionowe pole widzenia kamery (stopnie).</summary>
        public static float FieldOfView
        {
            get => PlayerPrefs.GetFloat(FovKey, DefaultFieldOfView);
            set => SetFloat(FovKey, Mathf.Clamp(value, 40f, 100f));
        }

        public static bool HeadBob
        {
            get => PlayerPrefs.GetInt(HeadBobKey, 1) == 1;
            set => SetInt(HeadBobKey, value ? 1 : 0);
        }

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, DefaultMasterVolume);
            set
            {
                SetFloat(VolumeKey, Mathf.Clamp01(value));
                AudioListener.volume = MasterVolume;
            }
        }

        /// <summary>Poziome FOV odpowiadające pionowemu przy danych proporcjach ekranu.</summary>
        public static float HorizontalFov(float verticalFov, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(verticalFov * Mathf.Deg2Rad / 2f) * aspect) * Mathf.Rad2Deg;

        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(SensitivityKey);
            PlayerPrefs.DeleteKey(InvertYKey);
            PlayerPrefs.DeleteKey(FovKey);
            PlayerPrefs.DeleteKey(HeadBobKey);
            PlayerPrefs.DeleteKey(VolumeKey);
            AudioListener.volume = MasterVolume;
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnStartup() => AudioListener.volume = MasterVolume;

        private static void SetFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            Changed?.Invoke();
        }

        private static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            Changed?.Invoke();
        }
    }
}
