using QuantumRoom.Atmosphere;
using QuantumRoom.Gameplay;
using QuantumRoom.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Komputer kwantowy (komora 07) zamiast zwykłego biurka z monitorami:
    /// • kriostat rozcieńczalnikowy w kształcie „żyrandola” – złote płyty kolejnych stopni chłodzenia,
    ///   pręty, wiązki kabli koncentrycznych, komora mieszania i świecący procesor na dole, szklana osłona;
    /// • konsola sterująca z dużym ekranem – edytor obwodów w motywie Q-CORE (fiolet, złoto, cyjan);
    /// • monitor logu na ścianie.
    /// Układ: ściana południowa w z = −3 (świat). Root w z = −2, więc ściana jest lokalnie w z = −1.
    /// </summary>
    internal static class QuantumCoreBuilder
    {
        private static readonly Color Violet = new Color(0.65f, 0.4f, 1f);
        private static readonly Color GoldGlow = new Color(1f, 0.75f, 0.35f);

        internal static (ExperimentController, SideMonitorUI) Build(Materials m, ExperimentDefinition def, TMP_FontAsset font)
        {
            var root = new GameObject("QuantumCore").transform;
            root.position = new Vector3(0, 0, -Depth / 2f + 1f);

            var experiment = root.gameObject.AddComponent<ExperimentController>();
            SetRef(experiment, "definition", def);

            BuildRefrigerator(root, m, font, experiment);
            BuildConsole(root, m, font, experiment, def);
            var log = StationBuilder.BuildLogMonitor(root, m, font, new Vector3(1.95f, 1.65f, -0.985f));
            return (experiment, log);
        }

        // ───────────────────────────── Kriostat „żyrandol” ─────────────────────────────

        private static void BuildRefrigerator(Transform root, Materials m, TMP_FontAsset font, ExperimentController experiment)
        {
            var gold = Materials.Get("M_Gold", new Color(1f, 0.74f, 0.32f), 0.85f, metallic: 1f);
            var copper = Materials.Get("M_Copper", new Color(0.85f, 0.45f, 0.3f), 0.75f, metallic: 1f);
            var qpuGlow = Materials.Get("M_QpuGlow", Color.black, 0.8f, emission: Violet * 3f);
            var ringGlow = Materials.Get("M_CoreRing", Color.black, 0.6f, emission: GoldGlow * 1.5f);
            var platformMat = Materials.Get("M_CorePlatform", new Color(0.07f, 0.06f, 0.09f), 0.6f, metallic: 0.5f);
            var glass = StationBuilder.UnlitAdditive("M_CoreGlass", new Color(0.6f, 0.45f, 1f, 0.035f));

            var c = new Vector3(-0.85f, 0, 0);
            var fridge = new GameObject("DilutionRefrigerator").transform;
            fridge.SetParent(root, false);
            fridge.localPosition = c;

            // Podest na podłodze z jarzącym się złotym pierścieniem i opisem
            N(Cylinder("Platform", fridge, new Vector3(0, 0.025f, 0), 1.3f, 0.05f, platformMat));
            Ring(fridge, 0.6f, 0.054f, ringGlow, 48);
            LabPropsBuilder.WorldText("Platform_Label", fridge, new Vector3(0, 0.056f, 0.45f), Quaternion.LookRotation(Vector3.down, Vector3.back),
                new Vector2(0.6f, 0.07f), "Q-CORE · 2 KUBITY · 12 mK", GoldGlow, font, FontStyles.Bold);

            // Mocowanie do sufitu
            N(Cylinder("Mount", fridge, new Vector3(0, 2.76f, 0), 1.0f, 0.08f, m.Steel));
            N(Cylinder("Mount_Stem", fridge, new Vector3(0, 2.66f, 0), 0.3f, 0.14f, m.Steel));
            for (int k = 0; k < 3; k++)
            {
                float a = k * 120f * Mathf.Deg2Rad;
                N(Cylinder("Mount_Pipe", fridge, new Vector3(Mathf.Cos(a) * 0.3f, 2.64f, Mathf.Sin(a) * 0.3f), 0.05f, 0.18f, m.Steel));
            }

            // Stopnie chłodzenia: złote płyty coraz mniejsze ku dołowi
            float[] ys = { 2.55f, 2.22f, 1.93f, 1.67f, 1.45f, 1.27f };
            float[] ds = { 0.92f, 0.8f, 0.68f, 0.57f, 0.47f, 0.38f };
            for (int i = 0; i < ys.Length; i++)
            {
                N(Cylinder($"Plate{i}", fridge, new Vector3(0, ys[i], 0), ds[i], 0.035f, gold));
                N(Cylinder($"Plate{i}_Rim", fridge, new Vector3(0, ys[i] - 0.022f, 0), ds[i] - 0.04f, 0.01f, copper));

                // Wymienniki ciepła i złącza na płycie
                for (int k = 0; k < 4; k++)
                {
                    float a = (k * 90f + i * 30f) * Mathf.Deg2Rad;
                    float r = ds[i] * 0.36f;
                    N(Box($"Plate{i}_Block", fridge, new Vector3(Mathf.Cos(a) * r, ys[i] + 0.04f, Mathf.Sin(a) * r), new Vector3(0.06f, 0.045f, 0.06f), copper));
                }
            }

            // Pręty i wiązki kabli koncentrycznych między płytami
            for (int i = 0; i < ys.Length - 1; i++)
            {
                float top = ys[i] - 0.018f, bottom = ys[i + 1] + 0.018f;
                float len = top - bottom, mid = (top + bottom) / 2f;
                float rodRadius = ds[i + 1] * 0.42f;
                for (int k = 0; k < 3; k++)
                {
                    float a = (k * 120f + i * 20f) * Mathf.Deg2Rad;
                    N(Cylinder("Rod", fridge, new Vector3(Mathf.Cos(a) * rodRadius, mid, Mathf.Sin(a) * rodRadius), 0.022f, len, gold));
                }
                float cableRadius = ds[i + 1] * 0.27f;
                for (int k = 0; k < 10; k++)
                {
                    float a = (k * 36f + 10f + i * 7f) * Mathf.Deg2Rad;
                    N(Cylinder("Coax", fridge, new Vector3(Mathf.Cos(a) * cableRadius, mid, Mathf.Sin(a) * cableRadius), 0.008f, len, k % 3 == 0 ? copper : m.Steel));
                }
            }

            // Komora mieszania, zimny palec i procesor kwantowy
            N(Cylinder("MixingChamber", fridge, new Vector3(0, 1.17f, 0), 0.2f, 0.16f, gold));
            N(Cylinder("ColdFinger", fridge, new Vector3(0, 1.05f, 0), 0.06f, 0.12f, copper));
            var qpu = N(Box("QPU", fridge, new Vector3(0, 0.985f, 0), new Vector3(0.12f, 0.018f, 0.12f), qpuGlow));
            var halo = N(StationBuilder.Primitive(PrimitiveType.Sphere, "QPU_Halo", fridge, new Vector3(0, 0.955f, 0), Quaternion.identity, Vector3.one * 0.07f, qpuGlow));

            var lightGo = new GameObject("QPU_Light");
            lightGo.transform.SetParent(fridge, false);
            lightGo.transform.localPosition = new Vector3(0, 0.93f, 0);
            var coreLight = lightGo.AddComponent<Light>();
            coreLight.type = LightType.Point;
            coreLight.color = Violet;
            coreLight.intensity = 2.2f;
            coreLight.range = 3.2f;
            coreLight.shadows = LightShadows.None;

            // Szklana osłona (ledwo widoczna, addytywna)
            N(Cylinder("GlassShield", fridge, new Vector3(0, 1.75f, 0), 1.12f, 1.9f, glass));

            // Jeden collider na całość – nie da się wejść w kriostat
            var col = fridge.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1.4f, 0);
            col.radius = 0.6f;
            col.height = 2.8f;

            var pulse = fridge.gameObject.AddComponent<QuantumCorePulse>();
            SetRef(pulse, "experiment", experiment);
            SetRef(pulse, "coreLight", coreLight);
            SetRefArray(pulse, "glowRenderers", new Object[] { qpu.GetComponent<Renderer>(), halo.GetComponent<Renderer>() });
        }

        private static void Ring(Transform parent, float radius, float y, Material material, int segments)
        {
            float segLength = 2f * Mathf.PI * radius / segments * 1.05f;
            for (int k = 0; k < segments; k++)
            {
                float a = k * Mathf.PI * 2f / segments;
                var pos = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                var tangent = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                N(StationBuilder.Primitive(PrimitiveType.Cube, "RingSeg", parent, pos, Quaternion.LookRotation(tangent, Vector3.up),
                    new Vector3(0.02f, 0.006f, segLength), material));
            }
        }

        // ───────────────────────────── Konsola sterująca ─────────────────────────────

        private static void BuildConsole(Transform root, Materials m, TMP_FontAsset font, ExperimentController experiment, ExperimentDefinition def)
        {
            var cabinet = Materials.Get("M_CoreConsole", new Color(0.09f, 0.08f, 0.11f), 0.7f, metallic: 0.6f);
            var gold = Materials.Get("M_Gold", new Color(1f, 0.74f, 0.32f), 0.85f, metallic: 1f);
            var holoKeys = Materials.Get("M_HoloKeys", Color.black, 0.8f, emission: Violet * 1.2f);
            var strip = Materials.Get("M_CoreRing", Color.black, 0.6f, emission: GoldGlow * 1.5f);
            var led = Materials.Get("M_QpuGlow", Color.black, 0.8f, emission: Violet * 3f);

            // Lokalny układ jak w zwykłym komputerze: ekran w (0; 1,12; −0,15), gracz od strony +z.
            var con = new GameObject("CoreConsole").transform;
            con.SetParent(root, false);
            con.localPosition = new Vector3(0.72f, 0, -0.35f);
            con.localRotation = Quaternion.Euler(0, -18f, 0); // ekran zwrócony lekko ku środkowi pokoju

            Box("Cabinet", con, new Vector3(0, 0.4f, -0.08f), new Vector3(1.05f, 0.8f, 0.5f), cabinet);
            Box("Cabinet_Trim", con, new Vector3(0, 0.81f, -0.08f), new Vector3(1.07f, 0.02f, 0.52f), gold);
            Box("Deck", con, new Vector3(0, 0.84f, 0.1f), new Vector3(1.0f, 0.04f, 0.32f), cabinet);
            N(Box("HoloKeyboard", con, new Vector3(0, 0.862f, 0.13f), new Vector3(0.55f, 0.004f, 0.17f), holoKeys));

            Box("Screen_Housing", con, new Vector3(0, 1.12f, -0.15f), new Vector3(0.96f, 0.61f, 0.05f), cabinet);
            N(Box("Screen_TopBar", con, new Vector3(0, 1.43f, -0.15f), new Vector3(0.96f, 0.012f, 0.055f), gold));
            N(Box("Screen_StripL", con, new Vector3(-0.49f, 1.12f, -0.13f), new Vector3(0.012f, 0.5f, 0.012f), strip));
            N(Box("Screen_StripR", con, new Vector3(0.49f, 1.12f, -0.13f), new Vector3(0.012f, 0.5f, 0.012f), strip));
            for (int k = 0; k < 5; k++)
                N(Box($"Led{k}", con, new Vector3(-0.36f + k * 0.18f, 0.66f, 0.172f), new Vector3(0.05f, 0.012f, 0.006f), led));
            LabPropsBuilder.WorldText("Console_Label", con, new Vector3(0, 0.45f, 0.174f), Quaternion.Euler(0, 180f, 0), new Vector2(0.5f, 0.1f),
                "Q-CORE", GoldGlow, font, FontStyles.Bold);

            var screenLight = new GameObject("ScreenLight").AddComponent<Light>();
            screenLight.transform.SetParent(con, false);
            screenLight.transform.localPosition = new Vector3(0, 1.12f, 0.35f);
            screenLight.type = LightType.Point;
            screenLight.color = new Color(0.75f, 0.55f, 1f);
            screenLight.intensity = 1.2f;
            screenLight.range = 3.5f;
            screenLight.shadows = LightShadows.Soft;

            var viewPoint = new GameObject("ViewPoint").transform;
            viewPoint.SetParent(con, false);
            viewPoint.localPosition = new Vector3(0, 1.12f, 0.42f);
            viewPoint.localRotation = Quaternion.Euler(0, 180f, 0);

            var focus = con.gameObject.AddComponent<FocusInteractable>();
            SetRef(focus, "viewPoint", viewPoint);
            var terminal = CircuitTerminalBuilder.Build(con, experiment, font, TerminalTheme.QuantumCore);
            UnityEventTools.AddPersistentListener(focus.OnFocusEntered, terminal.OnFocusEntered);
            UnityEventTools.AddPersistentListener(focus.OnFocusExited, terminal.OnFocusExited);
            EditorUtility.SetDirty(focus);
        }

        private static GameObject N(GameObject go) => StationBuilder.NoCollider(go);
    }
}
