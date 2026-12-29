using System.Collections.Generic;
using System.IO;
using QuantumRoom.Gameplay;
using QuantumRoom.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Stanowisko kafelkowe (zamiast komputera) pod ścianą południową:
    /// hologram sfery Blocha na postumencie, konsola z torem obwodu i przyciskiem POMIAR,
    /// regał z kafelkami bramek oraz dwa ekrany na ścianie (wyniki i log systemu).
    /// </summary>
    internal static class StationBuilder
    {
        private const float SlotSpacing = 0.28f;
        private const float SphereRadius = 0.3f;
        private static readonly Color HoloColor = new Color(0.35f, 0.85f, 1f);

        internal static (ExperimentController, SideMonitorUI) Build(Materials m, ExperimentDefinition def, TMP_FontAsset font)
        {
            var root = new GameObject("QuantumStation").transform;
            root.position = new Vector3(0, 0, -Depth / 2f + 1f); // konsola ok. 1,35 m od ściany

            var experiment = root.gameObject.AddComponent<ExperimentController>();
            SetRef(experiment, "definition", def);
            var station = root.gameObject.AddComponent<TileStation>();
            SetRef(station, "experiment", experiment);

            var bloch = BuildBlochSphere(root, m, font);
            var slots = BuildConsole(root, m, font, station, Mathf.Clamp(def.maxGates, 1, 5));
            var dispensers = BuildRack(root, m, font, station, def.GetPalette());
            var (header, stateText, message, results) = BuildDisplay(root, m, font);
            var log = BuildLogMonitor(root, m, font, new Vector3(1.3f, 1.72f, -0.985f), large: true);

            SetRef(station, "bloch", bloch);
            SetRefArray(station, "slots", slots.ToArray());
            SetRefArray(station, "dispensers", dispensers.ToArray());
            SetRef(station, "header", header);
            SetRef(station, "stateText", stateText);
            SetRef(station, "messageText", message);
            SetRef(station, "resultsText", results);

            var audio = AddAudio(root.gameObject, null, loop: false, volume: 0.8f, spatial: 1f, minDistance: 0.8f, maxDistance: 9f);
            SetRef(station, "audioSource", audio);
            SetRef(station, "pickClip", Clip("ui_beep"));
            SetRef(station, "placeClip", Clip("ui_confirm"));
            SetRef(station, "deniedClip", Clip("sfx_door_denied"));
            SetRef(station, "measureClip", Clip("sfx_measure_drone"));
            SetRef(station, "successClip", Clip("sfx_result_success"));
            SetRef(station, "failClip", Clip("sfx_result_fail"));

            return (experiment, log);
        }

        // ───────────────────────────── Sfera Blocha ─────────────────────────────

        private static BlochSphereView BuildBlochSphere(Transform root, Materials m, TMP_FontAsset font)
        {
            var holoShell = UnlitAdditive("M_HoloShell", new Color(HoloColor.r, HoloColor.g, HoloColor.b, 0.07f));
            var holoLine = UnlitAdditive("M_HoloLine", new Color(HoloColor.r, HoloColor.g, HoloColor.b, 0.55f));
            var holoAxis = UnlitAdditive("M_HoloAxis", new Color(HoloColor.r, HoloColor.g, HoloColor.b, 0.3f));
            var emitter = Materials.Get("M_HoloEmitter", Color.black, 0.8f, emission: HoloColor * 2.5f);
            var arrowMat = Materials.Get("M_BlochArrow", new Color(1f, 0.75f, 0.3f), 0.5f, emission: new Color(1f, 0.75f, 0.3f) * 2f);

            // Postument z emiterem
            var basePos = new Vector3(0, 0, -0.4f);
            NoCollider(Cylinder("Pedestal", root, basePos + new Vector3(0, 0.45f, 0), 0.5f, 0.9f, m.Metal));
            NoCollider(Cylinder("Pedestal_Cap", root, basePos + new Vector3(0, 0.915f, 0), 0.56f, 0.03f, m.Steel));
            NoCollider(Cylinder("Pedestal_Emitter", root, basePos + new Vector3(0, 0.935f, 0), 0.3f, 0.01f, emitter));
            var pedestalCollider = new GameObject("Pedestal_Collider").AddComponent<CapsuleCollider>();
            pedestalCollider.transform.SetParent(root, false);
            pedestalCollider.transform.localPosition = basePos + new Vector3(0, 0.9f, 0);
            pedestalCollider.radius = 0.3f;
            pedestalCollider.height = 1.8f;

            var sphere = new GameObject("BlochSphere").transform;
            sphere.SetParent(root, false);
            sphere.localPosition = basePos + new Vector3(0, 1.43f, 0);
            float r = SphereRadius;

            var shell = NoCollider(Primitive(PrimitiveType.Sphere, "Shell", sphere, Vector3.zero, Quaternion.identity, Vector3.one * (2f * r), holoShell));

            // Pierścienie (równik + 2 południki) z odcinków – obracają się powoli
            var rings = new GameObject("Rings").transform;
            rings.SetParent(sphere, false);
            Ring(rings, r, Quaternion.identity, holoLine, 40);
            Ring(rings, r, Quaternion.Euler(90f, 0, 0), holoLine, 40);
            Ring(rings, r, Quaternion.Euler(0, 0, 90f), holoLine, 40);

            // Osie
            NoCollider(Cylinder("Axis_Z", sphere, Vector3.zero, 0.008f, 2.3f * r, holoAxis));
            var axisX = NoCollider(Cylinder("Axis_X", sphere, Vector3.zero, 0.008f, 2.3f * r, holoAxis));
            axisX.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            var axisY = NoCollider(Cylinder("Axis_Y", sphere, Vector3.zero, 0.008f, 2.3f * r, holoAxis));
            axisY.transform.localRotation = Quaternion.Euler(90f, 0, 0);

            // Etykiety (czytelne od strony gracza, który stoi w +z i patrzy w −z)
            var facePlayer = Quaternion.Euler(0, 180f, 0);
            var labelColor = new Color(0.7f, 0.95f, 1f);
            LabPropsBuilder.WorldText("Label_0", sphere, new Vector3(0, r + 0.08f, 0), facePlayer, new Vector2(0.16f, 0.07f), "|0⟩", labelColor, font, FontStyles.Bold);
            LabPropsBuilder.WorldText("Label_1", sphere, new Vector3(0, -r - 0.08f, 0), facePlayer, new Vector2(0.16f, 0.07f), "|1⟩", labelColor, font, FontStyles.Bold);
            LabPropsBuilder.WorldText("Label_Plus", sphere, new Vector3(-r - 0.1f, 0, 0), facePlayer, new Vector2(0.16f, 0.07f), "|+⟩", labelColor, font, FontStyles.Bold);
            LabPropsBuilder.WorldText("Label_Minus", sphere, new Vector3(r + 0.1f, 0, 0), facePlayer, new Vector2(0.16f, 0.07f), "|−⟩", labelColor, font, FontStyles.Bold);
            LabPropsBuilder.WorldText("Title", sphere, new Vector3(0, r + 0.2f, 0), facePlayer, new Vector2(0.5f, 0.06f), "STAN KUBITU q0", HoloColor, font, FontStyles.Normal);

            // Strzałka stanu
            var pivot = new GameObject("ArrowPivot").transform;
            pivot.SetParent(sphere, false);
            var shaft = NoCollider(Cylinder("Arrow_Shaft", pivot, new Vector3(0, 0.43f * r, 0), 0.02f, 0.86f * r, arrowMat));
            var tip = NoCollider(Primitive(PrimitiveType.Sphere, "Arrow_Tip", pivot, new Vector3(0, 0.92f * r, 0), Quaternion.identity, Vector3.one * 0.065f, arrowMat));
            var hub = NoCollider(Primitive(PrimitiveType.Sphere, "Arrow_Hub", pivot, Vector3.zero, Quaternion.identity, Vector3.one * 0.045f, arrowMat));

            var glowGo = new GameObject("HoloLight");
            glowGo.transform.SetParent(sphere, false);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = HoloColor;
            glow.intensity = 1.6f;
            glow.range = 3.2f;
            glow.shadows = LightShadows.None;

            var view = sphere.gameObject.AddComponent<BlochSphereView>();
            SetRef(view, "arrowPivot", pivot);
            SetRefArray(view, "arrowRenderers", new Object[] { shaft.GetComponent<Renderer>(), tip.GetComponent<Renderer>(), hub.GetComponent<Renderer>() });
            SetRef(view, "rings", rings);
            SetRef(view, "shellRenderer", shell.GetComponent<Renderer>());
            SetRef(view, "glow", glow);
            return view;
        }

        private static void Ring(Transform parent, float radius, Quaternion orientation, Material material, int segments)
        {
            var ring = new GameObject("Ring").transform;
            ring.SetParent(parent, false);
            ring.localRotation = orientation;
            float segLength = 2f * Mathf.PI * radius / segments * 1.05f;
            for (int k = 0; k < segments; k++)
            {
                float a = k * Mathf.PI * 2f / segments;
                var pos = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                var tangent = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                NoCollider(Primitive(PrimitiveType.Cube, "Seg", ring, pos, Quaternion.LookRotation(tangent, Vector3.up),
                    new Vector3(0.006f, 0.006f, segLength), material));
            }
        }

        // ───────────────────────────── Konsola z torem obwodu ─────────────────────────────

        private static List<TileSlot> BuildConsole(Transform root, Materials m, TMP_FontAsset font, TileStation station, int slotCount)
        {
            var dark = Materials.Get("M_ConsoleDark", new Color(0.08f, 0.09f, 0.1f), 0.5f, metallic: 0.3f);
            var track = Materials.Get("M_TrackGlow", Color.black, 0.6f, emission: HoloColor * 1.8f);
            var tileBase = Materials.Get("M_TileBase", new Color(0.5f, 0.5f, 0.5f), 0.4f, emission: Color.white);
            var buttonRed = Materials.Get("M_ButtonRed", new Color(0.6f, 0.05f, 0.03f), 0.6f, emission: new Color(1f, 0.15f, 0.08f) * 1.5f);

            Box("Console_Body", root, new Vector3(0, 0.42f, 0.35f), new Vector3(1.8f, 0.84f, 0.45f), m.Metal, 1.2f);
            ConsoleDetails(root, m);

            // Pochylony pulpit (normalna w stronę gracza stojącego od północy)
            var panel = new GameObject("Console_Panel").transform;
            panel.SetParent(root, false);
            panel.localPosition = new Vector3(0, 0.9f, 0.4f);
            panel.localRotation = Quaternion.Euler(25f, 0, 0);
            NoCollider(Box("Panel_Plate", panel, Vector3.zero, new Vector3(1.8f, 0.04f, 0.55f), dark));
            var panelCollider = panel.gameObject.AddComponent<BoxCollider>();
            panelCollider.size = new Vector3(1.8f, 0.04f, 0.55f);

            // Tekst leżący na pulpicie: patrzymy „w dół” na blat, góra liter = dalsza krawędź
            var onPanel = Quaternion.LookRotation(Vector3.down, Vector3.back);
            float rowX0 = -0.2f - (slotCount - 1) * SlotSpacing / 2f;
            float rowX1 = -0.2f + (slotCount - 1) * SlotSpacing / 2f;

            NoCollider(Box("Track", panel, new Vector3((rowX0 + rowX1) / 2f, 0.022f, 0), new Vector3(rowX1 - rowX0 + 0.5f, 0.004f, 0.018f), track));
            LabPropsBuilder.WorldText("Track_In", panel, new Vector3(rowX0 - 0.27f, 0.024f, 0), onPanel, new Vector2(0.16f, 0.07f), "q0 |0⟩", HoloColor, font, FontStyles.Bold);
            LabPropsBuilder.WorldText("Track_Out", panel, new Vector3(rowX1 + 0.24f, 0.024f, 0), onPanel, new Vector2(0.1f, 0.07f), "▶M", HoloColor, font, FontStyles.Bold);
            LabPropsBuilder.WorldText("Track_Title", panel, new Vector3(-0.2f, 0.024f, -0.2f), onPanel, new Vector2(0.9f, 0.05f), "TOR OBWODU – POŁÓŻ KAFELKI [E]", new Color(0.5f, 0.75f, 0.85f), font, FontStyles.Normal);

            var slots = new List<TileSlot>();
            for (int i = 0; i < slotCount; i++)
            {
                var slot = new GameObject($"Slot{i}").transform;
                slot.SetParent(panel, false);
                slot.localPosition = new Vector3(rowX0 + i * SlotSpacing, 0.02f, 0);
                var col = slot.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.035f, 0);
                col.size = new Vector3(0.23f, 0.08f, 0.23f);

                NoCollider(Box("Plate", slot, new Vector3(0, 0.006f, 0), new Vector3(0.22f, 0.012f, 0.22f), dark));
                var tile = new GameObject("Tile").transform;
                tile.SetParent(slot, false);
                var tileBody = NoCollider(Box("Tile_Body", tile, new Vector3(0, 0.04f, 0), new Vector3(0.19f, 0.05f, 0.19f), tileBase));
                var label = LabPropsBuilder.WorldText("Tile_Label", tile, new Vector3(0, 0.067f, 0.01f), onPanel, new Vector2(0.15f, 0.12f), "?",
                    new Color(0.04f, 0.04f, 0.05f), font, FontStyles.Bold);
                var lockLabel = LabPropsBuilder.WorldText("Tile_Lock", tile, new Vector3(0, 0.067f, -0.075f), onPanel, new Vector2(0.12f, 0.028f), "SYSTEM",
                    new Color(0.04f, 0.04f, 0.05f), font, FontStyles.Bold);
                tile.gameObject.SetActive(false);

                var ts = slot.gameObject.AddComponent<TileSlot>();
                SetRef(ts, "station", station);
                var so = new SerializedObject(ts);
                so.FindProperty("index").intValue = i;
                so.ApplyModifiedPropertiesWithoutUndo();
                SetRef(ts, "tile", tile.gameObject);
                SetRef(ts, "tileRenderer", tileBody.GetComponent<Renderer>());
                SetRef(ts, "label", label);
                SetRef(ts, "lockLabel", lockLabel);
                slots.Add(ts);
            }

            // Przycisk POMIAR
            var button = new GameObject("RunButton").transform;
            button.SetParent(panel, false);
            button.localPosition = new Vector3(0.66f, 0.02f, 0.02f);
            var bcol = button.gameObject.AddComponent<BoxCollider>();
            bcol.center = new Vector3(0, 0.05f, 0);
            bcol.size = new Vector3(0.26f, 0.12f, 0.26f);
            NoCollider(Cylinder("Button_Base", button, new Vector3(0, 0.02f, 0), 0.22f, 0.04f, dark));
            NoCollider(Cylinder("Button_Ring", button, new Vector3(0, 0.042f, 0), 0.19f, 0.008f, m.LampRed));
            var cap = NoCollider(Cylinder("Button_Cap", button, new Vector3(0, 0.07f, 0), 0.15f, 0.05f, buttonRed));
            LabPropsBuilder.WorldText("Button_Label", panel, new Vector3(0.66f, 0.024f, 0.18f), onPanel, new Vector2(0.24f, 0.05f), "POMIAR", new Color(1f, 0.45f, 0.35f), font, FontStyles.Bold);
            var rb = button.gameObject.AddComponent<StationRunButton>();
            SetRef(rb, "station", station);
            SetRef(rb, "cap", cap.transform);

            var consoleLight = new GameObject("ConsoleLight").AddComponent<Light>();
            consoleLight.transform.SetParent(root, false);
            consoleLight.transform.localPosition = new Vector3(0, 1.5f, 0.9f);
            consoleLight.type = LightType.Point;
            consoleLight.color = HoloColor;
            consoleLight.intensity = 0.6f;
            consoleLight.range = 2f;
            consoleLight.shadows = LightShadows.None;
            return slots;
        }

        /// <summary>Boki, kratki, śruby, pas ostrzegawczy i przewody konsoli.</summary>
        private static void ConsoleDetails(Transform root, Materials m)
        {
            var kit = new MeshKit(1.2f);
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Box(new Vector3(s * 0.915f, 0.47f, 0.36f), new Vector3(0.05f, 0.94f, 0.56f), bevel: 0.012f);
                kit.Box(new Vector3(s * 0.45f, 0.5f, 0.578f), new Vector3(0.78f, 0.44f, 0.014f), bevel: 0.006f);
                foreach (float x in new[] { -0.36f, 0.36f })
                    foreach (float y in new[] { 0.31f, 0.69f })
                        kit.Cylinder(new Vector3(s * 0.45f + x, y, 0.588f), 0.02f, 0.01f, Quaternion.Euler(90f, 0, 0), 6);
                for (int i = 0; i < 9; i++)
                    kit.Box(new Vector3(s * 0.45f, 0.38f + i * 0.026f, 0.59f), new Vector3(0.5f, 0.007f, 0.02f), Quaternion.Euler(30f, 0, 0), 0.002f);
            }
            kit.Box(new Vector3(0, 0.05f, 0.35f), new Vector3(1.84f, 0.1f, 0.5f), bevel: 0.01f);
            kit.Emit("Console_Details", root, PropModels.DarkSteel);
            PropModels.HazardStrip("Console_Hazard", root, new Vector3(0, 0.21f, 0.5795f), Quaternion.Euler(0, 180f, 0), 1.76f, 0.07f);

            // Przewody z konsoli do postumentu sfery
            var cables = new MeshKit();
            for (int i = 0; i < 4; i++)
            {
                float x = -0.18f + i * 0.12f;
                cables.Tube(MeshKit.Curve(6, new Vector3(x, 0.4f, 0.13f), new Vector3(x * 1.3f, 0.05f, 0.02f), new Vector3(x * 1.2f, 0.02f, -0.08f), new Vector3(x * 0.7f, 0.12f, -0.2f)), 0.013f);
            }
            cables.Emit("Console_Cables", root, PropModels.Rubber);
        }

        // ───────────────────────────── Regał z kafelkami ─────────────────────────────

        private static List<TileDispenser> BuildRack(Transform root, Materials m, TMP_FontAsset font, TileStation station, PaletteItem[] palette)
        {
            var dark = Materials.Get("M_ConsoleDark", new Color(0.08f, 0.09f, 0.1f), 0.5f, metallic: 0.3f);
            var rack = new GameObject("TileRack").transform;
            rack.SetParent(root, false);
            rack.localPosition = new Vector3(1.32f, 0, 0.1f);

            Box("Rack_Top", rack, new Vector3(0, 0.78f, 0), new Vector3(0.5f, 0.04f, 0.95f), m.Metal, 1.2f);
            foreach (var (x, z) in new[] { (-0.22f, -0.43f), (0.22f, -0.43f), (-0.22f, 0.43f), (0.22f, 0.43f) })
                NoCollider(Box("Rack_Leg", rack, new Vector3(x, 0.38f, z), new Vector3(0.04f, 0.76f, 0.04f), m.Metal));
            LabPropsBuilder.WorldText("Rack_Sign", rack, new Vector3(-0.26f, 0.68f, 0), Quaternion.Euler(0, 90f, 0), new Vector2(0.6f, 0.08f),
                "BRAMKI – WEŹ KAFELEK [E]", new Color(0.5f, 0.75f, 0.85f), font, FontStyles.Bold);

            // Napis leżący na kafelku, czytany przez gracza stojącego od zachodu (patrzy w +x)
            var onRack = Quaternion.LookRotation(Vector3.down, Vector3.right);
            var list = new List<TileDispenser>();
            int count = palette.Length;
            for (int k = 0; k < count; k++)
            {
                string name = palette[k].Label(false);
                Color c = TileStation.GateColor(name);
                var mat = Materials.Get($"M_Tile_{name}", c * 0.6f, 0.4f, emission: c * 1.2f);

                var cubby = new GameObject($"Dispenser_{name}").transform;
                cubby.SetParent(rack, false);
                cubby.localPosition = new Vector3(0, 0.8f, (k - (count - 1) / 2f) * 0.28f);
                var col = cubby.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.04f, 0);
                col.size = new Vector3(0.25f, 0.1f, 0.25f);
                NoCollider(Box("Tray", cubby, new Vector3(0, 0.008f, 0), new Vector3(0.24f, 0.016f, 0.24f), dark));

                var tile = new GameObject("Tile").transform;
                tile.SetParent(cubby, false);
                tile.localPosition = new Vector3(0, 0.016f, 0);
                NoCollider(Box("Tile_Body", tile, new Vector3(0, 0.025f, 0), new Vector3(0.19f, 0.05f, 0.19f), mat));
                LabPropsBuilder.WorldText("Tile_Label", tile, new Vector3(0, 0.052f, 0), onRack, new Vector2(0.15f, 0.12f), name,
                    new Color(0.04f, 0.04f, 0.05f), font, FontStyles.Bold);

                var d = cubby.gameObject.AddComponent<TileDispenser>();
                SetRef(d, "station", station);
                var so = new SerializedObject(d);
                so.FindProperty("paletteIndex").intValue = k;
                so.ApplyModifiedPropertiesWithoutUndo();
                SetRef(d, "tileVisual", tile.gameObject);
                list.Add(d);
            }
            return list;
        }

        // ───────────────────────────── Ekrany na ścianie ─────────────────────────────

        private static (TMP_Text header, TMP_Text state, TMP_Text message, TMP_Text results) BuildDisplay(Transform root, Materials m, TMP_FontAsset font)
        {
            // Ściana południowa w z = −3 (świat); root w z = −2 → lokalnie −1.
            // Duży ekran 1,8 × 1,26 m na lewo od sfery Blocha – czytelny z całego pokoju.
            var housingPos = new Vector3(-1.2f, 1.62f, -0.985f);
            Box("Display_Housing", root, housingPos, new Vector3(1.88f, 1.34f, 0.05f), m.Plastic, 0.6f);
            PropModels.ScreenFrame(root, housingPos, new Vector2(1.9f, 1.36f), 1f, Height, m);
            var canvas = WallCanvas("DisplayCanvas", root, housingPos + new Vector3(0, 0, 0.03f), 1000, 700, 0.0018f);

            UiImage("Background", canvas, 0, 0, 1000, 700, TermBackground);
            var header = UiText("Header", canvas, 32, 22, 936, 48, 32, TermDim, TextAlignmentOptions.TopLeft, font);
            UiImage("HeaderLine", canvas, 32, 72, 936, 2, TermDim);
            var state = UiText("State", canvas, 32, 86, 936, 150, 28, TermAccent, TextAlignmentOptions.TopLeft, font);
            state.enableAutoSizing = true;
            state.fontSizeMin = 14;
            state.fontSizeMax = 28;
            var message = UiText("Message", canvas, 32, 250, 936, 300, 24, TermText, TextAlignmentOptions.TopLeft, font);
            message.enableAutoSizing = true;
            message.fontSizeMin = 14;
            message.fontSizeMax = 24;
            UiText("ResultsLabel", canvas, 32, 566, 936, 30, 20, TermDim, TextAlignmentOptions.TopLeft, font, "WYNIKI POMIARÓW");
            var results = UiText("Results", canvas, 32, 598, 936, 84, 54, TermAccent, TextAlignmentOptions.TopLeft, font);
            AddScanlines(canvas);

            var light = new GameObject("DisplayLight").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = housingPos + new Vector3(0, -0.1f, 0.45f);
            light.type = LightType.Point;
            light.color = TermAccent;
            light.intensity = 0.8f;
            light.range = 3f;
            light.shadows = LightShadows.None;
            return (header, state, message, results);
        }

        /// <param name="large">true = monitor 1,33 × 0,93 m (stanowisko z kubitem), false = 0,8 × 0,56 m.</param>
        internal static SideMonitorUI BuildLogMonitor(Transform root, Materials m, TMP_FontAsset font, Vector3 housingPos, bool large = false)
        {
            float scale = large ? 0.00133f : 0.0008f;
            Box("Log_Housing", root, housingPos, new Vector3(1000 * scale + 0.04f, 700 * scale + 0.04f, 0.05f), m.Plastic, 0.6f);
            PropModels.ScreenFrame(root, housingPos, new Vector2(1000 * scale + 0.05f, 700 * scale + 0.05f), 1f, Height, m);
            var canvas = WallCanvas("LogCanvas", root, housingPos + new Vector3(0, 0, 0.03f), 1000, 700, scale);
            UiImage("Background", canvas, 0, 0, 1000, 700, TermBackground);
            var header = UiText("Header", canvas, 32, 20, 936, 50, 34, TermDim, TextAlignmentOptions.TopLeft, font);
            var logText = UiText("Log", canvas, 32, 84, 936, 600, 28, TermText, TextAlignmentOptions.BottomLeft, font);
            logText.lineSpacing = 6;
            AddScanlines(canvas);

            var logSource = AddAudio(canvas.gameObject, null, loop: false, volume: 0.2f, spatial: 1f, minDistance: 0.5f, maxDistance: 4f);
            var log = canvas.gameObject.AddComponent<SideMonitorUI>();
            SetRef(log, "header", header);
            SetRef(log, "logText", logText);
            SetRef(log, "audioSource", logSource);
            // Bez piknięć przy każdym wpisie logu – w tle gra tylko muzyka.
            return log;
        }

        /// <summary>Canvas w przestrzeni świata na ścianie południowej, czytelny od strony pokoju (+z).</summary>
        private static RectTransform WallCanvas(string name, Transform parent, Vector3 localPosition, float w, float h, float scale)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            rt.sizeDelta = new Vector2(w, h);
            rt.localPosition = localPosition;
            rt.localRotation = Quaternion.Euler(0, 180f, 0);
            rt.localScale = Vector3.one * scale;
            return rt;
        }

        // ───────────────────────────── Pomocnicze ─────────────────────────────

        internal static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        internal static GameObject NoCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            return go;
        }

        /// <summary>Przezroczysty, addytywny materiał URP Unlit (hologram). Asset – shader trafia do buildu.</summary>
        internal static Material UnlitAdditive(string name, Color color)
        {
            string folder = "Assets/_Project/Materials";
            string path = $"{folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                Directory.CreateDirectory(folder);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
