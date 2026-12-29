using System.IO;
using QuantumRoom.Atmosphere;
using QuantumRoom.Gameplay;
using QuantumRoom.Player;
using QuantumRoom.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Buduje scenę Lab01: pokój, komputer kwantowy z terminalem, drzwi sterowane eksperymentem,
    /// gracza FPP, HUD i ekran końcowy.
    /// Menu: Quantum Room → Zbuduj scenę Lab01.
    /// </summary>
    public static class Lab01SceneBuilder
    {
        internal const string ScenePath = "Assets/_Project/Scenes/Lab01.unity";
        internal const string Lab02ScenePath = "Assets/_Project/Scenes/Lab02.unity";
        internal const string Lab03ScenePath = "Assets/_Project/Scenes/Lab03.unity";
        internal const string Lab04ScenePath = "Assets/_Project/Scenes/Lab04.unity";
        internal const string Lab05ScenePath = "Assets/_Project/Scenes/Lab05.unity";
        internal const string Lab06ScenePath = "Assets/_Project/Scenes/Lab06.unity";
        internal const string Lab07ScenePath = "Assets/_Project/Scenes/Lab07.unity";
        private const string MaterialFolder = "Assets/_Project/Materials";
        private const string TextureFolder = "Assets/_Project/Art/Textures";

        // Skala tekstur (metry na jedno powtórzenie): podłoga 6×6 płyt po 50 cm, ściany 12×12 kafelków po 15 cm.
        private const float FloorTileMeters = 3f;
        private const float WallTileMeters = 1.8f;
        private const float CeilingTileMeters = 2.5f;
        private const string TerminalFontPath = "Assets/_Project/Fonts/DejaVuSansMono.ttf";
        private const string TerminalFontAssetPath = "Assets/_Project/Fonts/DejaVuSansMono SDF.asset";
        private const string PostProfilePath = "Assets/_Project/Settings/PP_Lab.asset";
        private const string AudioFolder = "Assets/_Project/Audio/Generated";
        private const string TmpEssentialsPackage =
            "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        // Wymiary pokoju (m)
        internal const float Width = 5f;   // oś X
        internal const float Depth = 6f;   // oś Z
        internal const float Height = 2.8f;
        internal const float WallThickness = 0.2f;
        internal const float DoorWidth = 1.1f;
        internal const float DoorHeight = 2.1f;

        // Kolory terminala
        internal static readonly Color TermBackground = new Color(0.012f, 0.035f, 0.022f);
        internal static readonly Color TermText = new Color(0.72f, 0.95f, 0.8f);
        internal static readonly Color TermAccent = new Color(0.45f, 1f, 0.65f);
        internal static readonly Color TermDim = new Color(0.25f, 0.55f, 0.38f);
        internal static readonly Color TermBarBg = new Color(0.04f, 0.12f, 0.07f);

        private static bool _tmpImportAttempted;

        [MenuItem("Quantum Room/Zbuduj scenę Lab01", priority = 1)]
        public static void Build() => BuildLab(LabConfigs.Lab01, askOverwrite: true);

        [MenuItem("Quantum Room/Zbuduj scenę Lab02 (edytor obwodów)", priority = 2)]
        public static void BuildLab02() => BuildLab(LabConfigs.Lab02, askOverwrite: true);

        [MenuItem("Quantum Room/Zbuduj scenę Lab03 (interferencja)", priority = 3)]
        public static void BuildLab03() => BuildLab(LabConfigs.Lab03, askOverwrite: true);

        [MenuItem("Quantum Room/Zbuduj scenę Lab04 (rozkład)", priority = 4)]
        public static void BuildLab04() => BuildLab(LabConfigs.Lab04, askOverwrite: true);

        [MenuItem("Quantum Room/Zbuduj scenę Lab05 (faza)", priority = 5)]
        public static void BuildLab05() => BuildLab(LabConfigs.Lab05, askOverwrite: true);

        [MenuItem("Quantum Room/Zbuduj scenę Lab06 (splątanie)", priority = 6)]
        public static void BuildLab06() => BuildLab(LabConfigs.Lab06, askOverwrite: true);

        [MenuItem("Quantum Room/Zbuduj scenę Lab07 (orakulum)", priority = 7)]
        public static void BuildLab07() => BuildLab(LabConfigs.Lab07, askOverwrite: true);

        [MenuItem("Quantum Room/Zbuduj wszystko (menu + komory)", priority = 0)]
        public static void BuildAll()
        {
            if (IsPlaying()) return;
            if (!EnsureTmp()) return;
            if (!EditorUtility.DisplayDialog("Zbuduj wszystko",
                    "Sceny MainMenu i Lab01–Lab07 zostaną zbudowane od nowa (nadpisane). Kontynuować?", "Buduj", "Anuluj"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            LabConfig[] labs =
            {
                LabConfigs.Lab01, LabConfigs.Lab02, LabConfigs.Lab03, LabConfigs.Lab04,
                LabConfigs.Lab05, LabConfigs.Lab06, LabConfigs.Lab07,
            };

            // Błąd jednej sceny nie może po cichu przerwać reszty – zgłaszamy, która zawiodła.
            var failed = new System.Collections.Generic.List<string>();
            foreach (var lab in labs)
            {
                try
                {
                    BuildLab(lab, askOverwrite: false);
                }
                catch (System.Exception e)
                {
                    failed.Add(lab.Name);
                    Debug.LogException(e);
                }
            }

            try
            {
                MainMenuSceneBuilder.Build(askOverwrite: false);
            }
            catch (System.Exception e)
            {
                failed.Add("MainMenu");
                Debug.LogException(e);
            }

            MenuUiKit.UpdateBuildSettings();

            if (failed.Count > 0)
            {
                EditorUtility.DisplayDialog("Zbuduj wszystko – błędy",
                    "Nie udało się zbudować: " + string.Join(", ", failed) + ".\nSzczegóły w Console.", "OK");
                return;
            }
            EditorSceneManager.OpenScene(MenuUiKit.MainMenuScenePath);
            Debug.Log("Quantum Room: zbudowano wszystkie sceny. Otwarto MainMenu – naciśnij Play.");
        }

        /// <summary>Sprawdza zasoby TMP; przy braku importuje je i zwraca false (budowę trzeba ponowić / ruszy sama).</summary>
        private static bool EnsureTmp(LabConfig retryWith = null)
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null)
            {
                _tmpImportAttempted = false;
                return true;
            }

            if (!_tmpImportAttempted && ImportTmpEssentials(retryWith ?? LabConfigs.Lab01)) return false;

            EditorUtility.DisplayDialog("Brak TextMeshPro",
                "Nie udało się automatycznie zaimportować zasobów TextMeshPro.\n" +
                "Zrób to ręcznie: Window → TextMeshPro → Import TMP Essential Resources,\n" +
                "a potem ponów budowę sceny.",
                "OK");
            _tmpImportAttempted = false;
            return false;
        }

        /// <summary>Budowanie scen działa tylko poza trybem Play – inaczej Unity rzuca wyjątek.</summary>
        internal static bool IsPlaying()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
            EditorUtility.DisplayDialog("Tryb Play", "Najpierw zatrzymaj grę (przycisk Play), a potem buduj sceny.", "OK");
            return true;
        }

        internal static void BuildLab(LabConfig config, bool askOverwrite)
        {
            if (askOverwrite && IsPlaying()) return;
            if (!EnsureTmp(config)) return;

            if (askOverwrite)
            {
                if (File.Exists(config.ScenePath) && !EditorUtility.DisplayDialog($"{config.Name} już istnieje",
                        $"Scena {config.Name} zostanie zbudowana od nowa, a obecna wersja nadpisana. Kontynuować?", "Nadpisz", "Anuluj"))
                    return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LabRenderSettings.Apply();

            SetupLighting();
            var mats = new Materials();
            var terminalFont = GetOrCreateTerminalFont();
            var definition = GetOrCreateExperiment(config);

            BuildRoom(mats, config);
            // Komory różnią się stanowiskiem: komputer z edytorem obwodów albo fizyczne stanowisko kafelkowe ze sferą Blocha.
            bool station = config.TileStation && definition.qubitCount == 1 && definition.lockMode == LockMode.AllShotsMatch
                           && definition.playerCanEditCircuit;
            if (config.TileStation && !station)
                Debug.LogWarning($"Quantum Room: {config.Name} – stanowisko kafelkowe obsługuje tylko 1 kubit i zamek AllShotsMatch; używam komputera.");
            var (experiment, logMonitor) = station
                ? StationBuilder.Build(mats, definition, terminalFont)
                : config.QuantumCore
                    ? QuantumCoreBuilder.Build(mats, definition, terminalFont)
                    : BuildComputer(mats, definition, terminalFont);
            BuildMusic(experiment);
            BuildDoor(mats, experiment, config, terminalFont);
            var ceilingLight = BuildCeilingLamp(mats, config.CeilingLightColor);
            LabPropsBuilder.Build(mats, config, terminalFont);
            RoomDressingBuilder.Build(mats, config, LabPropsBuilder.LabNumber(config), terminalFont);
            if (config.MatrixPuzzle.HasValue && station)
                MatrixPuzzleBuilder.Build(config.MatrixPuzzle.Value, mats, terminalFont, experiment.GetComponent<TileStation>());
            var player = BuildPlayer();
            var endScreen = BuildHud(player, terminalFont, config);
            BuildEndTrigger(endScreen);
            BuildEventSystem();
            BuildAmbience();
            BuildPostProcessing();
            BuildAtmosphereDirector(experiment, ceilingLight, logMonitor, config);

            Directory.CreateDirectory(Path.GetDirectoryName(config.ScenePath));
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), config.ScenePath);
            MenuUiKit.UpdateBuildSettings();
            AssetDatabase.SaveAssets();

            Debug.Log($"Quantum Room: zbudowano scenę {config.ScenePath}.");
        }

        // ───────────────────────────── TextMeshPro ─────────────────────────────

        /// <summary>Importuje TMP Essential Resources bez okna dialogowego, po czym ponawia budowę sceny.</summary>
        private static LabConfig _retryAfterImport;

        private static bool ImportTmpEssentials(LabConfig retryWith)
        {
            string packagePath = Path.GetFullPath(TmpEssentialsPackage);
            if (!File.Exists(packagePath)) return false;

            _retryAfterImport = retryWith;
            _tmpImportAttempted = true;
            AssetDatabase.importPackageCompleted += OnTmpImportCompleted;
            AssetDatabase.importPackageFailed += OnTmpImportFailed;
            Debug.Log("Quantum Room: importuję TMP Essential Resources…");
            AssetDatabase.ImportPackage(packagePath, false);
            return true;
        }

        private static void OnTmpImportCompleted(string packageName)
        {
            UnsubscribeTmpImport();
            AssetDatabase.Refresh();
            EditorApplication.delayCall += RetryAfterImport;
        }

        private static void OnTmpImportFailed(string packageName, string error)
        {
            UnsubscribeTmpImport();
            Debug.LogError($"Quantum Room: import TMP nie powiódł się: {error}");
            EditorApplication.delayCall += RetryAfterImport; // pokaże instrukcję ręcznego importu
        }

        private static void RetryAfterImport() => BuildLab(_retryAfterImport ?? LabConfigs.Lab01, askOverwrite: true);

        private static void UnsubscribeTmpImport()
        {
            AssetDatabase.importPackageCompleted -= OnTmpImportCompleted;
            AssetDatabase.importPackageFailed -= OnTmpImportFailed;
        }

        /// <summary>
        /// Font asset TMP z DejaVu Sans Mono – ma znaki ⟩, ψ, √ i polskie litery,
        /// których brakuje w domyślnej czcionce TMP. Atlas dynamiczny: glify dodają się same.
        /// </summary>
        internal static TMP_FontAsset GetOrCreateTerminalFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TerminalFontAssetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(TerminalFontPath);
            if (font == null)
            {
                Debug.LogWarning($"Quantum Room: brak czcionki {TerminalFontPath} – terminal użyje domyślnej (bez znaku ⟩).");
                return null;
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            fontAsset.name = "DejaVuSansMono SDF";
            AssetDatabase.CreateAsset(fontAsset, TerminalFontAssetPath);

            fontAsset.atlasTextures[0].name = fontAsset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            fontAsset.material.name = fontAsset.name + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        private static ExperimentDefinition GetOrCreateExperiment(LabConfig config)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ExperimentDefinition>(config.ExperimentPath);
            if (existing != null) return existing; // zachowuje Twoje zmiany w tekstach

            var definition = ScriptableObject.CreateInstance<ExperimentDefinition>();
            config.ConfigureNewExperiment?.Invoke(definition);
            Directory.CreateDirectory(Path.GetDirectoryName(config.ExperimentPath));
            AssetDatabase.CreateAsset(definition, config.ExperimentPath);
            return definition;
        }

        // ───────────────────────────── Oświetlenie ─────────────────────────────

        private static void SetupLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.165f, 0.185f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.02f, 0.024f, 0.028f);
            RenderSettings.fogDensity = 0.03f;
        }

        // ───────────────────────────── Pokój ─────────────────────────────

        private sealed class RoomMaterials
        {
            public Material Floor, Wall, Ceiling;
            public float WallTile;
        }

        /// <summary>Materiały ścian, podłogi i sufitu wg motywu komory (osobne assety na komorę – Get nadpisuje kolor).</summary>
        private static RoomMaterials ThemedRoomMaterials(Materials m, LabConfig config)
        {
            var theme = config.Theme;
            if (theme == null)
                return new RoomMaterials { Floor = m.Floor, Wall = m.Wall, Ceiling = m.Ceiling, WallTile = WallTileMeters };

            string id = config.Name;
            return new RoomMaterials
            {
                Wall = Materials.Get($"M_Wall_{id}", theme.WallColor, 0.8f, metallic: theme.WallMetallic, textureSet: theme.WallSet),
                Floor = Materials.Get($"M_Floor_{id}", theme.FloorColor, 0.75f, metallic: theme.FloorMetallic, textureSet: theme.FloorSet),
                Ceiling = Materials.Get($"M_Ceiling_{id}", theme.CeilingColor, 0.5f, textureSet: "Concrete034"),
                WallTile = theme.WallMetersPerTile,
            };
        }

        /// <summary>Muzyka generowana na żywo; reaguje na wyniki eksperymentu.</summary>
        private static void BuildMusic(ExperimentController experiment)
        {
            var go = new GameObject("Music");
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            var music = go.AddComponent<ProceduralMusic>();
            SetRef(music, "experiment", experiment);
        }

        private static void BuildRoom(Materials baseMaterials, LabConfig config)
        {
            var room = new GameObject("Room").transform;
            var m = ThemedRoomMaterials(baseMaterials, config);

            Box("Floor", room, new Vector3(0, -0.05f, 0), new Vector3(Width, 0.1f, Depth), m.Floor, FloorTileMeters, bevel: false);
            Box("Ceiling", room, new Vector3(0, Height + 0.05f, 0), new Vector3(Width, 0.1f, Depth), m.Ceiling, CeilingTileMeters, bevel: false);

            float halfW = Width / 2f, halfD = Depth / 2f, halfT = WallThickness / 2f;
            float wallY = Height / 2f;

            Box("Wall_South", room, new Vector3(0, wallY, -halfD - halfT), new Vector3(Width + 2 * WallThickness, Height, WallThickness), m.Wall, m.WallTile, bevel: false);
            Box("Wall_East", room, new Vector3(halfW + halfT, wallY, 0), new Vector3(WallThickness, Height, Depth), m.Wall, m.WallTile, bevel: false);
            Box("Wall_West", room, new Vector3(-halfW - halfT, wallY, 0), new Vector3(WallThickness, Height, Depth), m.Wall, m.WallTile, bevel: false);

            // Ściana północna z otworem na drzwi pośrodku.
            float sideWidth = (Width + 2 * WallThickness - DoorWidth) / 2f;
            float sideX = DoorWidth / 2f + sideWidth / 2f;
            float z = halfD + halfT;
            Box("Wall_North_Left", room, new Vector3(-sideX, wallY, z), new Vector3(sideWidth, Height, WallThickness), m.Wall, m.WallTile, bevel: false);
            Box("Wall_North_Right", room, new Vector3(sideX, wallY, z), new Vector3(sideWidth, Height, WallThickness), m.Wall, m.WallTile, bevel: false);
            float lintelH = Height - DoorHeight;
            Box("Wall_North_Lintel", room, new Vector3(0, DoorHeight + lintelH / 2f, z), new Vector3(DoorWidth, lintelH, WallThickness), m.Wall, m.WallTile, bevel: false);

            // Korytarz za drzwiami (na razie ślepy).
            Box("Corridor_Floor", room, new Vector3(0, -0.05f, halfD + 1.5f), new Vector3(DoorWidth + 0.4f, 0.1f, 3f), m.Floor, FloorTileMeters, bevel: false);
            Box("Corridor_End", room, new Vector3(0, wallY, halfD + 3f), new Vector3(DoorWidth + 0.4f, Height, WallThickness), m.Wall, m.WallTile, bevel: false);
            Box("Corridor_Left", room, new Vector3(-(DoorWidth / 2f + 0.3f), wallY, halfD + 1.5f), new Vector3(WallThickness, Height, 3f), m.Wall, m.WallTile, bevel: false);
            Box("Corridor_Right", room, new Vector3(DoorWidth / 2f + 0.3f, wallY, halfD + 1.5f), new Vector3(WallThickness, Height, 3f), m.Wall, m.WallTile, bevel: false);
            Box("Corridor_Ceiling", room, new Vector3(0, Height + 0.05f, halfD + 1.5f), new Vector3(DoorWidth + 0.4f, 0.1f, 3f), m.Ceiling, CeilingTileMeters, bevel: false);

            // Sonda odbić: metal (biurko, kriostat) odbija pokój zamiast czarnego tła.
            // Realtime + OnAwake = jedno odświeżenie przy starcie sceny, bez wypiekania.
            var probeGo = new GameObject("ReflectionProbe");
            probeGo.transform.SetParent(room, false);
            probeGo.transform.localPosition = new Vector3(0, Height / 2f, 0);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(Width, Height, Depth);
            probe.boxProjection = true;
            probe.resolution = 128;
        }

        // ───────────────────────────── Komputer kwantowy ─────────────────────────────

        private static (ExperimentController, SideMonitorUI) BuildComputer(Materials m, ExperimentDefinition definition, TMP_FontAsset font)
        {
            const float sideYaw = 30f; // boczne monitory skręcone w stronę siedzącego przy biurku
            var leftPos = new Vector3(-0.72f, 1.05f, -0.05f);
            var rightPos = new Vector3(0.72f, 1.05f, -0.05f);
            // Obudowa o 2 cm szersza z każdej strony niż ekran (canvas 0,5 × 0,35 m) – widoczna ramka.
            var sideSize = new Vector3(0.54f, 0.39f, 0.04f);
            const float deskTop = 0.765f; // górna powierzchnia blatu

            float wallZ = -Depth / 2f;
            var root = new GameObject("QuantumComputer");
            root.transform.position = new Vector3(0, 0, wallZ + 0.45f);
            var t = root.transform;

            // Biurko – porysowana stal, UV w metrach (rysy w realnej skali)
            const float deskTile = 1.2f;
            Box("Desk_Top", t, new Vector3(0, 0.74f, 0), new Vector3(1.8f, 0.05f, 0.8f), m.Metal, deskTile);
            Box("Desk_LegL", t, new Vector3(-0.85f, 0.36f, 0), new Vector3(0.05f, 0.72f, 0.75f), m.Metal, deskTile);
            Box("Desk_LegR", t, new Vector3(0.85f, 0.36f, 0), new Vector3(0.05f, 0.72f, 0.75f), m.Metal, deskTile);
            Box("Desk_Back", t, new Vector3(0, 0.45f, -0.36f), new Vector3(1.65f, 0.5f, 0.02f), m.Metal, deskTile);

            // Monitory – plastikowe obudowy z ramką wokół ekranu (canvas leży tuż przed przednią ścianką)
            const float plasticTile = 0.6f;
            Box("Monitor_Main", t, new Vector3(0, 1.12f, -0.15f), new Vector3(0.96f, 0.61f, 0.05f), m.Plastic, plasticTile);
            Box("Monitor_Main_Back", t, new Vector3(0, 1.10f, -0.2f), new Vector3(0.5f, 0.32f, 0.06f), m.Plastic, plasticTile);
            Box("Monitor_Main_Stand", t, new Vector3(0, 0.84f, -0.22f), new Vector3(0.07f, 0.16f, 0.05f), m.Plastic, plasticTile);
            Box("Monitor_Main_Base", t, new Vector3(0, deskTop + 0.008f, -0.2f), new Vector3(0.3f, 0.016f, 0.2f), m.Plastic, plasticTile);

            var left = Box("Monitor_Left", t, leftPos, sideSize, m.Plastic, plasticTile);
            left.transform.localRotation = Quaternion.Euler(0, sideYaw, 0);
            var right = Box("Monitor_Right", t, rightPos, sideSize, m.Plastic, plasticTile);
            right.transform.localRotation = Quaternion.Euler(0, -sideYaw, 0);
            foreach (var (pos, yaw, name) in new[] { (leftPos, sideYaw, "Left"), (rightPos, -sideYaw, "Right") })
            {
                float standHeight = pos.y - sideSize.y / 2f - deskTop;
                var stand = Box($"Monitor_{name}_Stand", t, new Vector3(pos.x, deskTop + standHeight / 2f, pos.z - 0.03f),
                    new Vector3(0.05f, standHeight, 0.04f), m.Plastic, plasticTile);
                stand.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                var standBase = Box($"Monitor_{name}_Base", t, new Vector3(pos.x, deskTop + 0.007f, pos.z - 0.03f),
                    new Vector3(0.2f, 0.014f, 0.14f), m.Plastic, plasticTile);
                standBase.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            }

            // Klawiatura przed głównym monitorem, lekko pochylona
            var keyboard = Box("Keyboard", t, new Vector3(0, deskTop + 0.015f, 0.14f), new Vector3(0.46f, 0.022f, 0.16f), m.Plastic, plasticTile);
            keyboard.transform.localRotation = Quaternion.Euler(-4f, 0, 0);

            // Kriostat: szczotkowana stal z kołnierzami, pierścieniami i rurami do sufitu
            var cryoPos = new Vector3(1.55f, 0f, 0.05f);
            var cryo = Cylinder("Cryostat", t, cryoPos + new Vector3(0, 0.9f, 0), 0.55f, 1.8f, m.Steel);
            // Bez pętli dźwiękowych w tle – słychać tylko muzykę (ProceduralMusic).
            Cylinder("Cryostat_Base", t, cryoPos + new Vector3(0, 0.04f, 0), 0.64f, 0.08f, m.Metal);
            Cylinder("Cryostat_Flange", t, cryoPos + new Vector3(0, 1.8f, 0), 0.63f, 0.06f, m.Metal);
            Cylinder("Cryostat_Ring1", t, cryoPos + new Vector3(0, 0.62f, 0), 0.575f, 0.03f, m.Metal);
            Cylinder("Cryostat_Ring2", t, cryoPos + new Vector3(0, 1.22f, 0), 0.575f, 0.03f, m.Metal);
            float pipeLength = Height - 1.83f;
            Cylinder("Cryostat_Pipe1", t, cryoPos + new Vector3(0.12f, 1.83f + pipeLength / 2f, 0.05f), 0.07f, pipeLength, m.Steel);
            Cylinder("Cryostat_Pipe2", t, cryoPos + new Vector3(-0.1f, 1.83f + pipeLength / 2f, -0.08f), 0.05f, pipeLength, m.Steel);

            // Światło monitora
            var screenLight = new GameObject("ScreenLight").AddComponent<Light>();
            screenLight.transform.SetParent(t, false);
            screenLight.transform.localPosition = new Vector3(0, 1.12f, 0.35f);
            screenLight.type = LightType.Point;
            screenLight.color = new Color(0.45f, 1f, 0.65f);
            screenLight.intensity = 1.2f;
            screenLight.range = 3.5f;
            screenLight.shadows = LightShadows.Soft;

            // Punkt widoku trybu skupienia – na wprost głównego monitora, patrząc na ścianę (−Z).
            var viewPoint = new GameObject("ViewPoint").transform;
            viewPoint.SetParent(t, false);
            viewPoint.localPosition = new Vector3(0, 1.12f, 0.42f);
            viewPoint.localRotation = Quaternion.Euler(0, 180f, 0);

            // Eksperyment
            var experiment = root.AddComponent<ExperimentController>();
            SetRef(experiment, "definition", definition);

            // Terminal na głównym monitorze
            var focus = root.AddComponent<FocusInteractable>();
            SetRef(focus, "viewPoint", viewPoint);
            if (definition.playerCanEditCircuit)
            {
                var terminal = CircuitTerminalBuilder.Build(t, experiment, font);
                UnityEventTools.AddPersistentListener(focus.OnFocusEntered, terminal.OnFocusEntered);
                UnityEventTools.AddPersistentListener(focus.OnFocusExited, terminal.OnFocusExited);
            }
            else
            {
                var terminal = BuildTerminal(t, experiment, font);
                UnityEventTools.AddPersistentListener(focus.OnFocusEntered, terminal.OnFocusEntered);
                UnityEventTools.AddPersistentListener(focus.OnFocusExited, terminal.OnFocusExited);
            }
            EditorUtility.SetDirty(focus);

            // Boczne monitory: log systemu (lewy) i telemetria kriostatu (prawy).
            var logCanvas = BuildSideCanvas("LogCanvas", t, leftPos, sideYaw, sideSize.z);
            var logHeader = UiText("Header", logCanvas, 32, 20, 936, 50, 34, TermDim, TextAlignmentOptions.TopLeft, font);
            var logText = UiText("Log", logCanvas, 32, 84, 936, 600, 28, TermText, TextAlignmentOptions.BottomLeft, font);
            logText.lineSpacing = 6;
            AddScanlines(logCanvas);
            var logSource = AddAudio(logCanvas.gameObject, null, loop: false, volume: 0.2f, spatial: 1f, minDistance: 0.5f, maxDistance: 4f);
            var log = logCanvas.gameObject.AddComponent<SideMonitorUI>();
            SetRef(log, "header", logHeader);
            SetRef(log, "logText", logText);
            SetRef(log, "audioSource", logSource);
            // Bez piknięć przy każdym wpisie logu – w tle gra tylko muzyka.

            var telemetryCanvas = BuildSideCanvas("TelemetryCanvas", t, rightPos, -sideYaw, sideSize.z);
            var telemetryText = UiText("Telemetry", telemetryCanvas, 48, 40, 904, 620, 40, TermText, TextAlignmentOptions.TopLeft, font);
            AddScanlines(telemetryCanvas);
            var telemetry = telemetryCanvas.gameObject.AddComponent<CryostatTelemetryUI>();
            SetRef(telemetry, "text", telemetryText);

            return (experiment, log);
        }

        /// <summary>Canvas 1000×700 na ekranie bocznego monitora (0,5 × 0,35 m).</summary>
        private static RectTransform BuildSideCanvas(string name, Transform computer, Vector3 monitorPos, float yaw, float monitorDepth)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            var rt = (RectTransform)go.transform;
            rt.SetParent(computer, false);
            var rotation = Quaternion.Euler(0, yaw, 0);
            rt.localPosition = monitorPos + rotation * new Vector3(0, 0, monitorDepth / 2f + 0.003f);
            rt.localRotation = rotation * Quaternion.Euler(0, 180f, 0);
            rt.localScale = Vector3.one * 0.0005f;
            rt.sizeDelta = new Vector2(1000, 700);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            UiImage("Background", rt, 0, 0, 1000, 700, TermBackground);
            return rt;
        }

        /// <summary>Nakładka z liniami skanowania – dodawana jako ostatnia, żeby była na wierzchu.</summary>
        internal static void AddScanlines(RectTransform canvas)
        {
            var go = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvas, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.AddComponent<ScanlineOverlay>();
        }

        // ───────────────────────────── Terminal ─────────────────────────────

        /// <summary>World Space Canvas 1280×782 przeskalowany do ekranu monitora (0,9 × 0,55 m).</summary>
        private static QuantumTerminalUI BuildTerminal(Transform computer, ExperimentController experiment, TMP_FontAsset font)
        {
            var go = new GameObject("TerminalCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(computer, false);
            rt.localPosition = new Vector3(0, 1.12f, -0.122f); // tuż przed ekranem monitora
            rt.localRotation = Quaternion.Euler(0, 180f, 0);    // przodem do gracza
            rt.localScale = Vector3.one * 0.0007f;
            rt.sizeDelta = new Vector2(1280, 782);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var bg = UiImage("Background", rt, 0, 0, 1280, 782, TermBackground);
            bg.raycastTarget = true;

            UiText("HeaderLeft", rt, 32, 16, 600, 40, 24, TermDim, TextAlignmentOptions.TopLeft, font,
                "Q-LAB // TERMINAL KWANTOWY Q-01");
            var headerRight = UiText("HeaderRight", rt, 640, 16, 400, 40, 24, TermDim, TextAlignmentOptions.TopRight, font);
            ExitButton(rt, font);
            UiImage("HeaderLine", rt, 32, 60, 1216, 2, TermDim);

            var body = UiText("Body", rt, 32, 80, 1216, 250, 26, TermText, TextAlignmentOptions.TopLeft, font);
            body.lineSpacing = 8;

            UiText("StateLabel", rt, 32, 340, 400, 30, 22, TermDim, TextAlignmentOptions.TopLeft, font, "STAN UKŁADU");
            var state = UiText("StateText", rt, 32, 372, 840, 110, 42, TermAccent, TextAlignmentOptions.TopLeft, font);

            UiText("ProbLabel", rt, 32, 492, 500, 30, 22, TermDim, TextAlignmentOptions.TopLeft, font, "PRAWDOPODOBIEŃSTWO WYNIKU");
            UiText("P0Label", rt, 32, 530, 110, 40, 30, TermText, TextAlignmentOptions.Left, font, "P(0)");
            var fill0 = UiBar("Bar0", rt, 150, 536, 520, 30);
            var pct0 = UiText("P0Percent", rt, 690, 530, 160, 40, 30, TermText, TextAlignmentOptions.Left, font);
            UiText("P1Label", rt, 32, 580, 110, 40, 30, TermText, TextAlignmentOptions.Left, font, "P(1)");
            var fill1 = UiBar("Bar1", rt, 150, 586, 520, 30);
            var pct1 = UiText("P1Percent", rt, 690, 580, 160, 40, 30, TermText, TextAlignmentOptions.Left, font);

            UiText("ResultLabel", rt, 900, 340, 348, 30, 22, TermDim, TextAlignmentOptions.Top, font, "WYNIK POMIARU");
            UiImage("ResultFrame", rt, 940, 372, 268, 260, TermBarBg);
            var digit = UiText("ResultDigit", rt, 940, 372, 268, 260, 200, TermAccent, TextAlignmentOptions.Center, font);

            var (primary, primaryLabel) = UiButton("PrimaryButton", rt, 32, 650, 590, 70, font);
            var (secondary, secondaryLabel) = UiButton("SecondaryButton", rt, 658, 650, 590, 70, font);

            var footer = UiText("Footer", rt, 32, 738, 1216, 32, 20, TermDim, TextAlignmentOptions.Center, font);
            AddScanlines(rt);

            var audio = AddAudio(go, null, loop: false, volume: 0.7f, spatial: 1f, minDistance: 0.6f, maxDistance: 6f);

            var ui = go.AddComponent<QuantumTerminalUI>();
            SetRef(ui, "audioSource", audio);
            SetRef(ui, "typeClip", Clip("ui_type"));
            SetRef(ui, "beepClip", Clip("ui_beep"));
            SetRef(ui, "confirmClip", Clip("ui_confirm"));
            SetRef(ui, "measureClip", Clip("sfx_measure_drone"));
            SetRef(ui, "successClip", Clip("sfx_result_success"));
            SetRef(ui, "failClip", Clip("sfx_result_fail"));
            SetRef(ui, "experiment", experiment);
            SetRef(ui, "canvas", canvas);
            SetRef(ui, "canvasGroup", go.GetComponent<CanvasGroup>());
            SetRef(ui, "headerRight", headerRight);
            SetRef(ui, "body", body);
            SetRef(ui, "stateText", state);
            SetRef(ui, "resultDigit", digit);
            SetRef(ui, "footer", footer);
            SetRef(ui, "barFill0", fill0);
            SetRef(ui, "barFill1", fill1);
            SetRef(ui, "barPercent0", pct0);
            SetRef(ui, "barPercent1", pct1);
            SetRef(ui, "primaryButton", primary);
            SetRef(ui, "primaryLabel", primaryLabel);
            SetRef(ui, "secondaryButton", secondary);
            SetRef(ui, "secondaryLabel", secondaryLabel);
            return ui;
        }

        // ───────────────────────────── Drzwi ─────────────────────────────

        private static void BuildDoor(Materials m, ExperimentController experiment, LabConfig config, TMP_FontAsset font)
        {
            float z = Depth / 2f + WallThickness / 2f;
            var door = Box("Door", null, new Vector3(0, DoorHeight / 2f, z), new Vector3(DoorWidth - 0.05f, DoorHeight - 0.02f, 0.08f), m.Door);
            PropModels.DoorDetails(door.transform, m, "D-" + LabPropsBuilder.LabNumber(config), font);

            var interactable = door.AddComponent<SimpleInteractable>();
            var so = new SerializedObject(interactable);
            so.FindProperty("prompt").stringValue = "Drzwi (zamknięte)";
            so.FindProperty("debugMessage").stringValue = "Drzwi są zamknięte. Zamek reaguje na wynik eksperymentu.";
            so.ApplyModifiedPropertiesWithoutUndo();

            // Lampka statusu nad drzwiami.
            var lamp = Box("Door_StatusLamp", null, new Vector3(0, DoorHeight + 0.2f, z - 0.12f), new Vector3(0.2f, 0.08f, 0.04f), m.LampRed);
            var light = new GameObject("Door_StatusLight").AddComponent<Light>();
            light.transform.position = lamp.transform.position + new Vector3(0, 0, -0.12f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.15f, 0.1f);
            light.intensity = 0.6f;
            light.range = 2f;

            var systemGo = new GameObject("DoorSystem");
            systemGo.transform.position = door.transform.position;
            var doorAudio = AddAudio(systemGo, null, loop: false, volume: 0.9f, spatial: 1f, minDistance: 1f, maxDistance: 12f);
            var system = systemGo.AddComponent<DoorController>();
            SetRef(system, "audioSource", doorAudio);
            SetRef(system, "unlockClip", Clip("sfx_door_unlock"));
            SetRef(system, "slideClip", Clip("sfx_door_slide"));
            SetRef(system, "deniedClip", Clip("sfx_door_denied"));
            SetRef(system, "experiment", experiment);
            SetRef(system, "doorPanel", door.transform);
            SetRef(system, "interactable", interactable);
            SetRef(system, "statusLamp", lamp.GetComponent<Renderer>());
            SetRef(system, "statusLight", light);
        }

        private static void BuildEndTrigger(EndScreenUI endScreen)
        {
            var go = new GameObject("PrototypeEndTrigger");
            go.transform.position = new Vector3(0, 1f, Depth / 2f + 2f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(DoorWidth + 0.4f, 2f, 1.2f);
            var trigger = go.AddComponent<PrototypeEndTrigger>();
            SetRef(trigger, "endScreen", endScreen);
        }

        // ───────────────────────────── Lampa sufitowa ─────────────────────────────

        private static LightFlicker BuildCeilingLamp(Materials m, Color lightColor)
        {
            // Dwie świetlówki: główna nad środkiem pokoju i druga w tylnej części.
            // Obie steruje jeden LightFlicker, więc migają i gasną razem.
            var (lamp, light) = BuildCeilingFixture("Main", m, lightColor, 1.1f, 0f);
            var (backLamp, backLight) = BuildCeilingFixture("Back", m, lightColor, -1.6f, 7f);

            AudioSource buzz = null; // brzęczenie świetlówki usunięte – w tle gra tylko muzyka
            var sfx = AddAudio(light.gameObject, null, loop: false, volume: 1f, spatial: 1f, minDistance: 1f, maxDistance: 15f);

            var flicker = light.gameObject.AddComponent<LightFlicker>();
            SetRef(flicker, "targetLight", light);
            SetRef(flicker, "lampRenderer", lamp.GetComponent<Renderer>());
            SetRef(flicker, "buzzSource", buzz);
            SetRef(flicker, "sfxSource", sfx);
            SetRef(flicker, "lightOutClip", Clip("sfx_light_out"));
            var flickerSo = new SerializedObject(flicker);
            flickerSo.FindProperty("emissionColor").colorValue = lightColor;
            var extraLights = flickerSo.FindProperty("extraLights");
            extraLights.arraySize = 1;
            extraLights.GetArrayElementAtIndex(0).objectReferenceValue = backLight;
            var extraRenderers = flickerSo.FindProperty("extraLampRenderers");
            extraRenderers.arraySize = 1;
            extraRenderers.GetArrayElementAtIndex(0).objectReferenceValue = backLamp.GetComponent<Renderer>();
            flickerSo.ApplyModifiedPropertiesWithoutUndo();
            return flicker;
        }

        private static (GameObject lamp, Light light) BuildCeilingFixture(string name, Materials m, Color lightColor, float z, float tilt)
        {
            var lamp = PropModels.CeilingFixture(name, m, z, tilt);

            var light = new GameObject($"CeilingLight_{name}").AddComponent<Light>();
            light.transform.position = new Vector3(0, Height - 0.42f, z); // pod oprawą – mniej prześwietlony sufit, jaśniejsza podłoga
            light.type = LightType.Point;
            light.color = lightColor;
            light.intensity = 6f;
            light.range = 8f;
            light.shadows = LightShadows.Soft;
            return (lamp, light);
        }

        // ───────────────────────────── Dźwięk otoczenia ─────────────────────────────

        private static void BuildAmbience()
        {
            var go = new GameObject("Ambience");
            // Szum pomieszczenia usunięty – w tle gra tylko muzyka.
        }

        private static void BuildAtmosphereDirector(ExperimentController experiment, LightFlicker ceilingLight, SideMonitorUI logMonitor, LabConfig config)
        {
            var go = new GameObject("AtmosphereDirector");
            var stinger = AddAudio(go, Clip("sfx_stinger_low"), loop: false, volume: 0.9f, spatial: 0f, minDistance: 1f, maxDistance: 10f, playOnAwake: false);
            var director = go.AddComponent<AtmosphereDirector>();
            SetRef(director, "experiment", experiment);
            SetRef(director, "ceilingLight", ceilingLight);
            SetRef(director, "logMonitor", logMonitor);
            SetRef(director, "stingerSource", stinger);
            if (config.AmbientLog != null) SetStringArray(director, "ambientLog", config.AmbientLog);
            if (config.EventLog != null) SetStringArray(director, "eventLog", config.EventLog);
        }

        internal static void SetStringArray(Object target, string field, string[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ───────────────────────────── Post-processing ─────────────────────────────

        private static void BuildPostProcessing()
        {
            var go = new GameObject("PostProcessing");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = GetOrCreatePostProfile();
        }

        /// <summary>
        /// Profil efektów: ACES, bloom świecących ekranów, winieta, ziarno, lekka aberracja.
        /// Tworzony raz – późniejsze zmiany w Inspektorze nie zostaną nadpisane.
        /// </summary>
        private static VolumeProfile GetOrCreatePostProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (existing != null) return existing;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Directory.CreateDirectory(Path.GetDirectoryName(PostProfilePath));
            AssetDatabase.CreateAsset(profile, PostProfilePath);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.value = TonemappingMode.ACES;

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = 0.4f;
            color.contrast.value = 12f;
            color.saturation.value = -15f;
            color.colorFilter.value = new Color(0.92f, 1f, 0.96f);
            color.hueShift.overrideState = false;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1f;
            bloom.intensity.value = 0.6f;
            bloom.scatter.value = 0.65f;
            bloom.tint.overrideState = false;
            bloom.dirtTexture.overrideState = false;
            bloom.dirtIntensity.overrideState = false;

            var vignette = profile.Add<Vignette>(true);
            vignette.color.value = Color.black;
            vignette.intensity.value = 0.38f;
            vignette.smoothness.value = 0.45f;
            vignette.center.overrideState = false;
            vignette.rounded.overrideState = false;

            var grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Medium2;
            grain.intensity.value = 0.35f;
            grain.response.value = 0.8f;
            grain.texture.overrideState = false;

            var aberration = profile.Add<ChromaticAberration>(true);
            aberration.intensity.value = 0.15f;

            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ───────────────────────────── Gracz ─────────────────────────────

        private static GameObject BuildPlayer()
        {
            var player = new GameObject("Player");
            // Start pod ścianą wschodnią, plecami do komputera – gracz musi się rozejrzeć.
            player.transform.SetPositionAndRotation(new Vector3(1.6f, 0f, 1.6f), Quaternion.Euler(0, 60f, 0));

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.3f;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(player.transform, false);
            pivot.localPosition = new Vector3(0, 1.65f, 0);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 60f; // pionowo ≈ 90° poziomo przy 16:9 – standard w grach FPP
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraFovFromSettings>();

            var cameraData = cam.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var input = player.AddComponent<PlayerInputReader>();

            var fpc = player.AddComponent<FirstPersonController>();
            SetRef(fpc, "input", input);
            SetRef(fpc, "cameraPivot", pivot);

            var interactor = player.AddComponent<PlayerInteractor>();
            SetRef(interactor, "input", input);
            SetRef(interactor, "viewCamera", cam);

            var focus = player.AddComponent<PlayerFocus>();
            SetRef(focus, "input", input);
            SetRef(focus, "controller", fpc);
            SetRef(focus, "interactor", interactor);
            SetRef(focus, "cameraTransform", camGo.transform);

            var highlighter = player.AddComponent<InteractableHighlighter>();
            SetRef(highlighter, "controller", fpc);
            SetRef(highlighter, "focus", focus);
            SetRef(highlighter, "highlightMaterial", GetOrCreateHighlightMaterial());

            var stepSource = AddAudio(player, null, loop: false, volume: 1f, spatial: 0f, minDistance: 1f, maxDistance: 10f);
            var footsteps = player.AddComponent<FootstepAudio>();
            SetRef(footsteps, "controller", fpc);
            SetRef(footsteps, "source", stepSource);
            SetRefArray(footsteps, "clips", new Object[] { Clip("step_1"), Clip("step_2"), Clip("step_3"), Clip("step_4") });

            return player;
        }

        /// <summary>
        /// Materiał podświetlenia przy kucaniu: URP Unlit, przezroczysty, addytywny, bez zapisu głębi.
        /// Asset (a nie materiał tworzony w grze) – dzięki temu shader trafia do buildu.
        /// </summary>
        private static Material GetOrCreateHighlightMaterial()
        {
            string path = $"{MaterialFolder}/M_InteractHighlight.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                Directory.CreateDirectory(MaterialFolder);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetFloat("_Surface", 1f);   // Transparent
            mat.SetFloat("_Blend", 2f);     // Additive
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Back);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", new Color(0.45f, 1f, 0.65f, 0.3f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ───────────────────────────── HUD ─────────────────────────────

        private static EndScreenUI BuildHud(GameObject player, TMP_FontAsset font, LabConfig config)
        {
            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var crosshairGo = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            crosshairGo.transform.SetParent(canvasGo.transform, false);
            var crossRect = crosshairGo.GetComponent<RectTransform>();
            crossRect.sizeDelta = new Vector2(6, 6);
            var crossImage = crosshairGo.GetComponent<Image>();
            crossImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            crossImage.color = new Color(1f, 1f, 1f, 0.7f);
            crossImage.raycastTarget = false;

            var promptGo = new GameObject("Prompt", typeof(RectTransform), typeof(TextMeshProUGUI));
            promptGo.transform.SetParent(canvasGo.transform, false);
            var promptRect = promptGo.GetComponent<RectTransform>();
            promptRect.anchoredPosition = new Vector2(0, -70);
            promptRect.sizeDelta = new Vector2(800, 50);
            var prompt = promptGo.GetComponent<TextMeshProUGUI>();
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.fontSize = 28;
            prompt.color = new Color(0.8f, 0.9f, 0.85f, 0.9f);
            prompt.raycastTarget = false;
            prompt.text = string.Empty;

            var ui = canvasGo.AddComponent<InteractionPromptUI>();
            SetRef(ui, "interactor", player.GetComponent<PlayerInteractor>());
            SetRef(ui, "focus", player.GetComponent<PlayerFocus>());
            SetRef(ui, "crosshair", crossRect);
            SetRef(ui, "promptText", prompt);

            var noteViewer = BuildNoteViewer(canvasGo, player);
            var intro = BuildChamberIntro(canvasGo, player, font);
            BuildControlsHint(canvasGo, player, font, intro, noteViewer);
            BuildCornerTip(canvasGo, font, intro);
            var pause = BuildPauseMenu(canvasGo.transform, player, font);
            SetRef(pause, "noteViewer", noteViewer);

            // Ekran końcowy – czarna plansza na całym ekranie, na początku niewidoczna.
            var endGo = new GameObject("EndScreen", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            var endRect = (RectTransform)endGo.transform;
            endRect.SetParent(canvasGo.transform, false);
            endRect.anchorMin = Vector2.zero;
            endRect.anchorMax = Vector2.one;
            endRect.offsetMin = endRect.offsetMax = Vector2.zero;
            endGo.GetComponent<Image>().color = Color.black;
            var endGroup = endGo.GetComponent<CanvasGroup>();
            endGroup.alpha = 0f;
            endGroup.blocksRaycasts = false;

            var endTextGo = new GameObject("EndText", typeof(RectTransform), typeof(TextMeshProUGUI));
            var endTextRect = (RectTransform)endTextGo.transform;
            endTextRect.SetParent(endRect, false);
            endTextRect.anchorMin = new Vector2(0.15f, 0.2f);
            endTextRect.anchorMax = new Vector2(0.85f, 0.8f);
            endTextRect.offsetMin = endTextRect.offsetMax = Vector2.zero;
            var endText = endTextGo.GetComponent<TextMeshProUGUI>();
            if (font != null) endText.font = font;
            endText.fontSize = 40;
            endText.enableAutoSizing = true; // podsumowanie wydłuża tekst – w razie potrzeby czcionka się zmniejsza
            endText.fontSizeMin = 22;
            endText.fontSizeMax = 40;
            endText.color = TermAccent;
            endText.alignment = TextAlignmentOptions.Center;
            endText.text = string.Empty;

            var endScreen = endGo.AddComponent<EndScreenUI>();
            SetRef(endScreen, "group", endGroup);
            SetRef(endScreen, "text", endText);
            var endSo = new SerializedObject(endScreen);
            endSo.FindProperty("message").stringValue = config.EndMessage;
            endSo.FindProperty("nextScene").stringValue = config.NextScene ?? string.Empty;
            endSo.ApplyModifiedPropertiesWithoutUndo();
            SetRef(pause, "endScreen", endScreen);
            return endScreen;
        }

        /// <summary>Podgląd notatki: przyciemnienie + kartka z odręcznym tekstem (czcionka domyślna – nie terminalowa).</summary>
        private static NoteViewerUI BuildNoteViewer(GameObject hud, GameObject player)
        {
            var root = MenuUiKit.Stretch("NoteViewer", hud.transform, new Color(0f, 0f, 0f, 0.75f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var paper = MenuUiKit.CenteredPanel("Paper", root, 820, 900, new Color(0.86f, 0.83f, 0.74f));
            paper.localRotation = Quaternion.Euler(0, 0, -1.5f);
            UiImage("Stain", paper, 560, 40, 200, 200, new Color(0.55f, 0.42f, 0.25f, 0.12f));
            var text = UiText("Text", paper, 70, 70, 680, 720, 34, new Color(0.12f, 0.1f, 0.12f),
                TextAlignmentOptions.TopLeft, null);
            text.fontStyle = FontStyles.Italic;
            text.lineSpacing = 12f;
            UiText("Hint", root, 0, 0, 0, 0, 24, new Color(0.8f, 0.85f, 0.82f, 0.8f), TextAlignmentOptions.Center, null,
                "[E] / [Esc]  odłóż");
            var hint = (RectTransform)root.Find("Hint");
            hint.anchorMin = new Vector2(0f, 0f);
            hint.anchorMax = new Vector2(1f, 0f);
            hint.pivot = new Vector2(0.5f, 0f);
            hint.anchoredPosition = new Vector2(0, 30);
            hint.sizeDelta = new Vector2(0, 40);

            var sfx = AddAudio(hud, null, loop: false, volume: 0.6f, spatial: 0f, minDistance: 1f, maxDistance: 10f);
            var viewer = hud.AddComponent<NoteViewerUI>();
            SetRef(viewer, "input", player.GetComponent<PlayerInputReader>());
            SetRef(viewer, "controller", player.GetComponent<FirstPersonController>());
            SetRef(viewer, "interactor", player.GetComponent<PlayerInteractor>());
            SetRef(viewer, "group", group);
            SetRef(viewer, "text", text);
            SetRef(viewer, "sfxSource", sfx);
            SetRef(viewer, "openClip", Clip("ui_beep"));
            return viewer;
        }

        /// <summary>Plansza wejścia do komory: czarne tło, numer i nazwa komory.</summary>
        private static ChamberIntroUI BuildChamberIntro(GameObject hud, GameObject player, TMP_FontAsset font)
        {
            var root = MenuUiKit.Stretch("ChamberIntro", hud.transform, Color.black);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var panel = MenuUiKit.CenteredPanel("Labels", root, 1400, 260);
            var title = UiText("Title", panel, 0, 20, 1400, 110, 84, TermAccent, TextAlignmentOptions.Center, font);
            title.characterSpacing = 12f;
            var subtitle = UiText("Subtitle", panel, 0, 150, 1400, 70, 40, TermDim, TextAlignmentOptions.Center, font);
            subtitle.characterSpacing = 20f;

            var sfx = AddAudio(hud, null, loop: false, volume: 0.5f, spatial: 0f, minDistance: 1f, maxDistance: 10f);
            var intro = hud.AddComponent<ChamberIntroUI>();
            SetRef(intro, "group", group);
            SetRef(intro, "titleText", title);
            SetRef(intro, "subtitleText", subtitle);
            SetRef(intro, "controller", player.GetComponent<FirstPersonController>());
            SetRef(intro, "interactor", player.GetComponent<PlayerInteractor>());
            SetRef(intro, "sfxSource", sfx);
            SetRef(intro, "typeClip", Clip("ui_type"));
            return intro;
        }

        /// <summary>Wskazówka w prawym górnym rogu: w kartkach na podłodze mogą być podpowiedzi.</summary>
        private static void BuildCornerTip(GameObject hud, TMP_FontAsset font, ChamberIntroUI intro)
        {
            const float w = 620, h = 110;
            var panel = UiRect("CornerTip", hud.transform, 0, 0, w, h);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-36, -36);
            var bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color(TermBackground.r, TermBackground.g, TermBackground.b, 0.85f);
            bg.raycastTarget = false;
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            UiImage("Stripe", panel, 0, 0, 6, h, new Color(1f, 0.8f, 0.45f));
            var text = UiText("Text", panel, 26, 14, w - 44, h - 24, 24, TermText, TextAlignmentOptions.TopLeft, font,
                "<color=#FFCC73>WSKAZÓWKA</color>\nŚwiecące kartki na podłodze mogą zawierać podpowiedzi do zagadki.");
            text.enableAutoSizing = true;
            text.fontSizeMin = 16;
            text.fontSizeMax = 24;

            var tip = hud.AddComponent<CornerTipUI>();
            SetRef(tip, "group", group);
            SetRef(tip, "text", text);
            SetRef(tip, "intro", intro);
            var so = new SerializedObject(tip);
            so.FindProperty("message").stringValue = text.text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Panel sterowania po lewej stronie ekranu (nie blokuje gry).</summary>
        private static void BuildControlsHint(GameObject hud, GameObject player, TMP_FontAsset font, ChamberIntroUI intro, NoteViewerUI noteViewer)
        {
            const float w = 640, h = 470;
            var panel = UiRect("ControlsHint", hud.transform, 0, 0, w, h);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 0.5f);
            panel.anchoredPosition = new Vector2(40, 0);
            panel.gameObject.AddComponent<Image>().color = new Color(TermBackground.r, TermBackground.g, TermBackground.b, 0.88f);
            panel.GetComponent<Image>().raycastTarget = false;
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            UiImage("Frame", panel, 0, 0, w, 4, TermDim);
            UiText("Title", panel, 28, 18, w - 56, 44, 32, TermAccent, TextAlignmentOptions.TopLeft, font, "STEROWANIE");

            string key = "#" + ColorUtility.ToHtmlStringRGB(TermAccent);
            string Row(string keys, string action) => $"<color={key}>{keys}</color><pos=42%>{action}";
            string rows = string.Join("\n",
                Row("W A S D", "ruch"),
                Row("Mysz", "rozglądanie się"),
                Row("Shift", "bieg"),
                Row("Spacja", "skok"),
                Row("Ctrl / C", "kucanie + podświetlenie"),
                Row("E", "użyj / przeczytaj"),
                Row("Mysz (LPM)", "obsługa komputera"),
                Row("Esc / Tab", "odejdź od komputera"),
                Row("Esc", "pauza"));
            var body = UiText("Rows", panel, 28, 76, w - 56, 320, 24, TermText, TextAlignmentOptions.TopLeft, font, rows);
            body.lineSpacing = 10;
            body.textWrappingMode = TextWrappingModes.NoWrap;

            UiText("Footer", panel, 28, h - 52, w - 56, 32, 20, TermDim, TextAlignmentOptions.TopLeft, font,
                "[H] ukryj / pokaż sterowanie");

            var hint = hud.AddComponent<ControlsHintUI>();
            SetRef(hint, "group", group);
            SetRef(hint, "intro", intro);
            SetRef(hint, "focus", player.GetComponent<PlayerFocus>());
            SetRef(hint, "noteViewer", noteViewer);
        }

        /// <summary>Menu pauzy: przyciemnienie + panel z przyciskami + panel ustawień.</summary>
        private static PauseMenuUI BuildPauseMenu(Transform hud, GameObject player, TMP_FontAsset font)
        {
            var root = MenuUiKit.Stretch("PauseMenu", hud, new Color(0f, 0f, 0f, 0.8f));

            var page = MenuUiKit.CenteredPanel("MainPage", root, 760, 600, TermBackground);
            UiImage("Frame", page, 0, 0, 760, 4, TermDim);
            UiText("Title", page, 0, 30, 760, 80, 60, TermAccent, TextAlignmentOptions.Center, font, "PAUZA");
            var resume = MenuUiKit.MenuButton("ResumeButton", page, 130, 140, 500, 70, font, "[ WZNÓW ]");
            var settingsButton = MenuUiKit.MenuButton("SettingsButton", page, 130, 230, 500, 70, font, "[ USTAWIENIA ]");
            var menuButton = MenuUiKit.MenuButton("MainMenuButton", page, 130, 320, 500, 70, font, "[ MENU GŁÓWNE ]");
            var quitButton = MenuUiKit.MenuButton("QuitButton", page, 130, 410, 500, 70, font, "[ WYJDŹ Z GRY ]");
            UiText("Hint", page, 0, 530, 760, 40, 22, TermDim, TextAlignmentOptions.Center, font, "[Esc] wznów");

            var settings = MenuUiKit.BuildSettingsPanel(root, font);

            var pause = hud.gameObject.AddComponent<PauseMenuUI>();
            SetRef(pause, "input", player.GetComponent<PlayerInputReader>());
            SetRef(pause, "focus", player.GetComponent<PlayerFocus>());
            SetRef(pause, "controller", player.GetComponent<FirstPersonController>());
            SetRef(pause, "interactor", player.GetComponent<PlayerInteractor>());
            SetRef(pause, "root", root.gameObject);
            SetRef(pause, "mainPage", page.gameObject);
            SetRef(pause, "settings", settings);
            SetRef(pause, "resumeButton", resume);
            SetRef(pause, "settingsButton", settingsButton);
            SetRef(pause, "mainMenuButton", menuButton);
            SetRef(pause, "quitButton", quitButton);
            return pause;
        }

        private static void BuildEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            // AddComponent w edytorze wywołuje Reset() modułu, który sam przypisuje trwały asset
            // DefaultInputActions. Nie wołać AssignDefaultActions() – podmienia go na obiekt tymczasowy,
            // który po zmianie sceny jest niszczony (wyjątek przy budowie kolejnej sceny).
            go.AddComponent<InputSystemUIInputModule>();
        }

        // ───────────────────────────── Pomocnicze: UI ─────────────────────────────

        /// <summary>RectTransform liczony od lewego górnego rogu rodzica (x w prawo, y w dół).</summary>
        internal static RectTransform UiRect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        internal static TextMeshProUGUI UiText(string name, Transform parent, float x, float y, float w, float h,
            float size, Color color, TextAlignmentOptions alignment, TMP_FontAsset font, string text = "")
        {
            var t = UiRect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.text = text;
            return t;
        }

        internal static Image UiImage(string name, Transform parent, float x, float y, float w, float h, Color color)
        {
            var img = UiRect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Pasek: tło + wypełnienie, którego szerokość ustawia anchorMax.x (0..1).</summary>
        internal static RectTransform UiBar(string name, Transform parent, float x, float y, float w, float h)
        {
            var bg = UiImage(name, parent, x, y, w, h, TermBarBg);
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fill = (RectTransform)fillGo.transform;
            fill.SetParent(bg.transform, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.5f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var img = fillGo.GetComponent<Image>();
            img.color = TermAccent;
            img.raycastTarget = false;
            return fill;
        }

        internal static (Button, TextMeshProUGUI) UiButton(string name, Transform parent, float x, float y, float w, float h, TMP_FontAsset font, bool startActive = false)
        {
            var rt = UiRect(name, parent, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.white;

            var button = rt.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(0.05f, 0.18f, 0.1f);
            colors.highlightedColor = new Color(0.12f, 0.4f, 0.22f);
            colors.selectedColor = new Color(0.12f, 0.4f, 0.22f);
            colors.pressedColor = new Color(0.3f, 0.75f, 0.45f);
            colors.disabledColor = new Color(0.05f, 0.08f, 0.06f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.targetGraphic = img;

            var label = UiText("Label", rt, 0, 0, w, h, 28, TermAccent, TextAlignmentOptions.Center, font);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

            rt.gameObject.SetActive(startActive);
            return (button, label);
        }

        // ───────────────────────────── Pomocnicze: scena ─────────────────────────────

        /// <param name="metersPerTile">
        /// &gt; 0 = UV w metrach świata (tekstura powtarza się co tyle metrów, kafelki mają stały rozmiar
        /// i łączą się między sąsiednimi elementami); 0 = standardowe UV sześcianu.
        /// </param>
        internal static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material,
            float metersPerTile = 0f, bool bevel = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            // Fazowane krawędzie łapią światło; drobiazgi (diody, kartki) zostają zwykłym sześcianem.
            float thin = Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z));
            if (bevel && thin >= 0.01f)
                go.GetComponent<MeshFilter>().sharedMesh = new MeshKit().Box(Vector3.zero, scale, bevel: Mathf.Clamp(thin * 0.12f, 0.002f, 0.012f)).ToScaledMesh(name + "_Mesh", scale);
            if (metersPerTile > 0f) ApplyWorldUVs(go, metersPerTile);
            return go;
        }

        /// <summary>Walec o podanej średnicy i wysokości (prymityw Unity ma wysokość 2 jednostek).</summary>
        internal static GameObject Cylinder(string name, Transform parent, Vector3 localPosition, float diameter, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = new Vector3(diameter, height / 2f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (diameter >= 0.04f)
                go.GetComponent<MeshFilter>().sharedMesh = new MeshKit().Cylinder(Vector3.zero, diameter, height, segments: 28, bevel: 0.005f).ToScaledMesh(name + "_Mesh", go.transform.localScale);
            return go;
        }

        /// <summary>
        /// Rzutowanie planarne UV z pozycji świata na każdą ścianę sześcianu. Siatka jest kopią
        /// (zapisywaną w scenie), więc każdy element ma własne UV dopasowane do rozmiaru.
        /// </summary>
        private static void ApplyWorldUVs(GameObject go, float metersPerTile)
        {
            var filter = go.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.name = go.name + "_WorldUV";

            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = go.transform.TransformPoint(vertices[i]);
                Vector3 n = normals[i];
                Vector2 projected =
                    Mathf.Abs(n.y) > 0.5f ? new Vector2(p.x, p.z) :   // podłoga / sufit
                    Mathf.Abs(n.x) > 0.5f ? new Vector2(p.z, p.y) :   // ściany wschód / zachód
                    new Vector2(p.x, p.y);                             // ściany północ / południe
                uv[i] = projected / metersPerTile;
            }

            mesh.uv = uv;
            mesh.RecalculateTangents(); // normal mapa musi pasować do nowego kierunku UV
            filter.sharedMesh = mesh;
        }

        /// <summary>
        /// Przycisk „[ ✕ ODEJDŹ ]” w prawym górnym rogu ekranu terminala 1280×782 – odejście od komputera
        /// myszą, oprócz Esc/Tab.
        /// </summary>
        internal static (Button, TextMeshProUGUI) ExitButton(RectTransform terminalCanvas, TMP_FontAsset font)
        {
            var (button, label) = UiButton("ExitButton", terminalCanvas, 1060, 6, 188, 44, font, startActive: true);
            label.text = "[ ✕ ODEJDŹ ]";
            label.fontSize = 20;
            button.gameObject.AddComponent<ExitFocusButton>();
            return (button, label);
        }

        internal static AudioClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{name}.wav");
            if (clip == null) Debug.LogWarning($"Quantum Room: brak dźwięku {name}.wav – uruchom Tools/generate_audio.py.");
            return clip;
        }

        internal static AudioSource AddAudio(GameObject go, AudioClip clip, bool loop, float volume, float spatial,
            float minDistance, float maxDistance, bool? playOnAwake = null)
        {
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = spatial;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            source.playOnAwake = playOnAwake ?? (loop && clip != null);
            return source;
        }

        internal static void SetRefArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"Brak pola '{field}' w {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Materiały (URP Lit), tworzone raz i zapisywane w Assets/_Project/Materials.
        /// Podłoga, ściany i sufit mają tekstury PBR z ambientCG (CC0) – kolor bazowy działa jak przyciemnienie,
        /// żeby laboratorium zostało ponure.
        /// </summary>
        internal sealed class Materials
        {
            // Przy zestawach tekstur „smoothness” jest mnożnikiem połysku z mapy chropowatości.
            public readonly Material Floor = Get("M_Floor", new Color(0.55f, 0.54f, 0.52f), 0.8f, textureSet: "Tiles141");
            public readonly Material Wall = Get("M_Wall", new Color(0.62f, 0.66f, 0.66f), 0.9f, textureSet: "Tiles133D");
            public readonly Material Ceiling = Get("M_Ceiling", new Color(0.42f, 0.42f, 0.43f), 0.5f, textureSet: "Concrete034");
            public readonly Material Metal = Get("M_Metal", new Color(0.62f, 0.63f, 0.65f), 0.85f, metallic: 0.5f, textureSet: "Metal038");
            public readonly Material Steel = Get("M_Steel", new Color(0.92f, 0.93f, 0.95f), 0.9f, metallic: 0.55f, textureSet: "Metal012");
            public readonly Material Plastic = Get("M_Plastic", new Color(0.6f, 0.6f, 0.6f), 0.7f, textureSet: "Plastic012A");
            public readonly Material Door = Get("M_Door", new Color(0.2f, 0.22f, 0.22f), 0.45f, metallic: 0.7f);
            public readonly Material Screen = Get("M_Screen", Color.black, 0.9f, emission: new Color(0.25f, 0.9f, 0.5f) * 1.5f);
            public readonly Material ScreenDim = Get("M_ScreenDim", Color.black, 0.9f, emission: new Color(0.15f, 0.45f, 0.35f) * 0.8f);
            public readonly Material LampWhite = Get("M_LampWhite", Color.white, 0.5f, emission: new Color(0.8f, 0.9f, 1f) * 2f);
            public readonly Material LampRed = Get("M_LampRed", Color.black, 0.5f, emission: new Color(1f, 0.1f, 0.05f) * 2f);

            internal static Material Get(string name, Color baseColor, float smoothness, float metallic = 0f, Color? emission = null,
                string textureSet = null)
            {
                string path = $"{MaterialFolder}/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    mat = new Material(shader);
                    Directory.CreateDirectory(MaterialFolder);
                    AssetDatabase.CreateAsset(mat, path);
                }

                mat.SetColor("_BaseColor", baseColor);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", metallic);
                if (emission.HasValue)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emission.Value);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                if (textureSet != null) ApplyTextureSet(mat, textureSet, metallic);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            /// <summary>Kolor + normal mapa + (opcjonalnie) AO z folderu Art/Textures/&lt;zestaw&gt;.</summary>
            private static void ApplyTextureSet(Material mat, string set, float metallic)
            {
                string prefix = $"{TextureFolder}/{set}/{set}";
                var color = LoadTexture(prefix + "_Color.jpg", TextureKind.Color);
                var normal = LoadTexture(prefix + "_Normal.jpg", TextureKind.Normal);
                var ao = LoadTexture(prefix + "_AO.jpg", TextureKind.Linear);
                var metallicSmoothness = GetMetallicSmoothness(prefix, metallic);

                if (metallicSmoothness != null)
                {
                    // URP Lit: R = metaliczność, A = połysk (× suwak Smoothness).
                    mat.SetTexture("_MetallicGlossMap", metallicSmoothness);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }

                if (color == null)
                {
                    Debug.LogWarning($"Quantum Room: brak tekstury {prefix}_Color.jpg – materiał {mat.name} bez tekstury.");
                    return;
                }

                mat.SetTexture("_BaseMap", color);
                mat.SetTexture("_MainTex", color);

                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", 1f);
                    mat.EnableKeyword("_NORMALMAP");
                }

                if (ao != null)
                {
                    mat.SetTexture("_OcclusionMap", ao);
                    mat.SetFloat("_OcclusionStrength", 1f);
                    mat.EnableKeyword("_OCCLUSIONMAP");
                }
            }

            /// <summary>
            /// Mapa URP „metallic + smoothness” wygenerowana z mapy chropowatości ambientCG:
            /// R = stała metaliczność, A = 1 − roughness. Zapisywana raz jako PNG obok tekstur.
            /// Dzięki temu rysy i przetarcia błyszczą inaczej niż reszta powierzchni.
            /// </summary>
            private static Texture2D GetMetallicSmoothness(string prefix, float metallic)
            {
                string outPath = $"{prefix}_MS{Mathf.RoundToInt(metallic * 100)}.png";
                var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
                if (existing != null) return existing;

                string roughPath = prefix + "_Roughness.jpg";
                if (!(AssetImporter.GetAtPath(roughPath) is TextureImporter roughImporter)) return null;
                if (!roughImporter.isReadable || roughImporter.sRGBTexture ||
                    roughImporter.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    roughImporter.isReadable = true;
                    roughImporter.sRGBTexture = false;
                    roughImporter.textureCompression = TextureImporterCompression.Uncompressed;
                    roughImporter.SaveAndReimport();
                }

                var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);
                if (rough == null) return null;

                Color[] src = rough.GetPixels();
                var dst = new Color[src.Length];
                for (int i = 0; i < src.Length; i++)
                    dst[i] = new Color(metallic, 0f, 0f, 1f - src[i].r);

                var tex = new Texture2D(rough.width, rough.height, TextureFormat.RGBA32, false, true);
                tex.SetPixels(dst);
                tex.Apply();
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);

                AssetDatabase.ImportAsset(outPath);
                if (AssetImporter.GetAtPath(outPath) is TextureImporter outImporter)
                {
                    outImporter.sRGBTexture = false;
                    outImporter.anisoLevel = 8;
                    outImporter.wrapMode = TextureWrapMode.Repeat;
                    outImporter.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
            }

            private enum TextureKind { Color, Normal, Linear }

            /// <summary>Ustawia import (normal mapa, sRGB, powtarzanie, filtrowanie anizotropowe) i wczytuje teksturę.</summary>
            private static Texture2D LoadTexture(string path, TextureKind kind)
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return null;

                bool changed = false;
                if (kind == TextureKind.Normal && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    changed = true;
                }
                if (kind == TextureKind.Linear && importer.sRGBTexture)
                {
                    importer.sRGBTexture = false; // AO to dane, nie kolor
                    changed = true;
                }
                if (importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    changed = true;
                }
                if (importer.anisoLevel < 8)
                {
                    importer.anisoLevel = 8; // ostra podłoga pod kątem patrzenia
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();

                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }
    }
}
