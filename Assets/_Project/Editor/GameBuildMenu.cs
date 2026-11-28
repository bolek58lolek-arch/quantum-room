using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace QuantumRoom.EditorTools
{
    /// <summary>Build gry na Windows (64-bit) do folderu Builds/Windows.</summary>
    public static class GameBuildMenu
    {
        private const string OutputPath = "Builds/Windows/QuantumRoom.exe";

        [MenuItem("Quantum Room/Zbuduj grę (Windows)")]
        public static void BuildWindows()
        {
            if (Lab01SceneBuilder.IsPlaying()) return;
            MenuUiKit.UpdateBuildSettings();
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

            if (!scenes.Contains(Lab01SceneBuilder.ScenePath))
            {
                EditorUtility.DisplayDialog("Brak sceny Lab01", "Najpierw zbuduj scenę: Quantum Room → Zbuduj scenę Lab01.", "OK");
                return;
            }
            if (!scenes.Contains(MenuUiKit.MainMenuScenePath) && !EditorUtility.DisplayDialog("Brak menu głównego",
                    "Gra wystartuje od razu w laboratorium (bez menu). Zbudować mimo to?", "Buduj", "Anuluj"))
                return;

            PlayerSettings.productName = "Quantum Room";
            PlayerSettings.bundleVersion = "0.7";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.runInBackground = false;

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Quantum Room: build gotowy – {OutputPath} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} s).");
                EditorUtility.RevealInFinder(OutputPath);
            }
            else
            {
                Debug.LogError($"Quantum Room: build nie powiódł się ({summary.result}, błędów: {summary.totalErrors}). Szczegóły w konsoli.");
            }
        }
    }
}
