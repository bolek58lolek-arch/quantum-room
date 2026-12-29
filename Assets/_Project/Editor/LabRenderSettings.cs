using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Ustawienia URP, bez których komory są płaskie: cienie świateł punktowych (całe oświetlenie gry to światła
    /// punktowe), Forward+ (bez limitu świateł na obiekt) i SSAO (ciemne styki przedmiotów z podłogą i ścianami).
    /// </summary>
    internal static class LabRenderSettings
    {
        internal static void Apply()
        {
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset pipeline)) return;

            var so = new SerializedObject(pipeline);
            Set(so, "m_AdditionalLightShadowsSupported", p => p.boolValue = true);
            Set(so, "m_AdditionalLightsShadowmapResolution", p => p.intValue = 4096);
            Set(so, "m_SoftShadowsSupported", p => p.boolValue = true);
            Set(so, "m_ReflectionProbeBoxProjection", p => p.boolValue = true);
            Set(so, "m_ShadowDistance", p => p.floatValue = 15f); // komora ma 6 m – krótszy zasięg = ostrzejsze cienie
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            var list = so.FindProperty("m_RendererDataList");
            for (int i = 0; list != null && i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is UniversalRendererData data) Configure(data);
        }

        private static void Configure(UniversalRendererData data)
        {
            data.renderingMode = RenderingMode.ForwardPlus;

            ScreenSpaceAmbientOcclusion ssao = null;
            foreach (var feature in data.rendererFeatures)
                if (feature is ScreenSpaceAmbientOcclusion existing) ssao = existing;

            if (ssao == null)
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "SSAO";
                AssetDatabase.AddObjectToAsset(ssao, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long localId);

                var rendererSo = new SerializedObject(data);
                var features = rendererSo.FindProperty("m_RendererFeatures");
                features.arraySize++;
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = ssao;
                var map = rendererSo.FindProperty("m_RendererFeatureMap");
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                rendererSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var so = new SerializedObject(ssao);
            Set(so, "m_Settings.Intensity", p => p.floatValue = 2.2f);
            Set(so, "m_Settings.Radius", p => p.floatValue = 0.22f);
            Set(so, "m_Settings.DirectLightingStrength", p => p.floatValue = 0.35f);
            Set(so, "m_Settings.Falloff", p => p.floatValue = 20f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }

        private static void Set(SerializedObject so, string field, System.Action<SerializedProperty> apply)
        {
            var property = so.FindProperty(field);
            if (property == null) Debug.LogWarning($"Quantum Room: brak pola '{field}' w {so.targetObject.name} (inna wersja URP?).");
            else apply(property);
        }
    }
}
