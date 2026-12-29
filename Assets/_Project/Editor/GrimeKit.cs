using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Proceduralne tekstury brudu (zacieki, plamy, kałuże, smugi) i materiały do nich.
    /// Tekstury powstają raz w Art/Textures/Grime – można je podmienić własnymi o tych samych nazwach.
    /// </summary>
    internal static class GrimeKit
    {
        private const string Folder = "Assets/_Project/Art/Textures/Grime";
        private const string MaterialFolder = "Assets/_Project/Materials";

        /// <summary>Zacieki spływające od góry.</summary>
        internal static Material Leak => Decal("M_GrimeLeak", Texture("T_Leak", 256, 512, LeakPixel), 0.35f);
        /// <summary>Nieregularna plama brudu.</summary>
        internal static Material Stain => Decal("M_GrimeStain", Texture("T_Stain", 512, 512, StainPixel), 0.2f);
        /// <summary>Pas brudu przy krawędzi (najciemniejszy na dole).</summary>
        internal static Material Edge => Decal("M_GrimeEdge", Texture("T_Edge", 1024, 256, EdgePixel), 0.15f);
        /// <summary>Zaschnięte, ciemnoczerwone smugi.</summary>
        internal static Material Smear => Decal("M_GrimeSmear", Texture("T_Smear", 512, 512, SmearPixel), 0.45f);
        /// <summary>Kałuża – prawie przezroczysta, ale mocno odbija światło.</summary>
        internal static Material Puddle => Decal("M_Puddle", Texture("T_Puddle", 512, 512, PuddlePixel), 0.97f, keepSpecular: true);
        /// <summary>Pasy ostrzegawcze (nieprzezroczyste, przetarte).</summary>
        internal static Material Hazard
        {
            get
            {
                var mat = Lab01SceneBuilder.Materials.Get("M_Hazard", Color.white, 0.35f);
                mat.SetTexture("_BaseMap", Texture("T_Hazard", 512, 64, HazardPixel));
                return mat;
            }
        }

        internal static Texture2D SoftDot => Texture("T_SoftDot", 64, 64, (u, v) =>
        {
            float d = Mathf.Clamp01(1f - 2f * Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f));
            return new Color(1, 1, 1, d * d);
        });

        /// <summary>Płaska naklejka; obrót jak dla tekstu 3D (oś z patrzy w ścianę).</summary>
        internal static GameObject Place(string name, Transform parent, Vector3 position, Quaternion rotation, Vector2 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // ───────────── Tekstury ─────────────

        private static Color LeakPixel(float u, float v)
        {
            float column = Mathf.Pow(Noise(u * 14f, 0.3f, 4), 1.6f);
            float length = 0.25f + 0.95f * Noise(u * 7f, 9.1f, 3);
            float down = 1f - v; // 0 = góra
            float a = column * Mathf.Clamp01((length - down) / 0.45f) * Mathf.Clamp01(down * 14f + 0.4f);
            a *= 0.65f + 0.5f * Noise(u * 30f, v * 6f, 3);
            a *= Mathf.Clamp01(Mathf.Min(u, 1f - u) * 7f);
            return Rgb(0.07f, 0.045f, 0.025f, a * 1.7f);
        }

        private static Color StainPixel(float u, float v)
        {
            float d = Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f) * 2f;
            float n = Noise(u * 5f + 3f, v * 5f + 7f, 5);
            float a = Mathf.Clamp01((1f - d) * 1.4f) * Mathf.Clamp01((n - 0.32f) * 2.6f);
            return Rgb(0.045f, 0.035f, 0.025f, a * 0.85f);
        }

        private static Color EdgePixel(float u, float v)
        {
            float height = 0.35f + 0.6f * Noise(u * 22f, 2.7f, 4);
            float a = Mathf.Pow(Mathf.Clamp01(1f - v / height), 1.5f) * (0.55f + 0.6f * Noise(u * 60f, v * 12f, 4));
            return Rgb(0.03f, 0.025f, 0.018f, a);
        }

        private static Color SmearPixel(float u, float v)
        {
            // Cztery równoległe ślady palców ciągnięte w dół
            float a = 0f;
            for (int i = 0; i < 4; i++)
            {
                float center = 0.26f + i * 0.155f + 0.05f * (Noise(v * 2.5f + i * 5f, 1.3f, 2) - 0.5f);
                float width = 0.05f * (0.55f + 0.7f * v);
                float end = 0.08f + 0.14f * Noise(i * 3.7f, 5.5f, 1) + Mathf.Abs(i - 1.4f) * 0.06f;
                float across = Mathf.Clamp01(1f - Mathf.Abs(u - center) / width);
                float along = Mathf.Clamp01((v - end) * 3f) * Mathf.Clamp01((0.95f - v) * 12f);
                a = Mathf.Max(a, Mathf.Sqrt(across) * along);
            }
            a *= 0.35f + 0.9f * Noise(u * 40f, v * 7f, 4);
            return Rgb(0.14f, 0.012f, 0.008f, a);
        }

        private static Color PuddlePixel(float u, float v)
        {
            float d = Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f) * 2f;
            float shape = 1f - d + 0.75f * (Noise(u * 3.2f + 11f, v * 3.2f + 4f, 3) - 0.5f);
            return Rgb(0.012f, 0.014f, 0.014f, Mathf.SmoothStep(0f, 1f, (shape - 0.22f) * 7f) * 0.5f);
        }

        private static Color HazardPixel(float u, float v)
        {
            bool dark = Mathf.Repeat(u * 8f + v, 1f) < 0.5f; // 8 pasów na 8 szerokości tekstury – pod kątem 45°
            float wear = Noise(u * 40f, v * 6f, 4);
            Color c = dark ? new Color(0.05f, 0.05f, 0.05f) : new Color(0.8f, 0.55f, 0.06f);
            return Color.Lerp(c, new Color(0.2f, 0.19f, 0.18f), Mathf.Clamp01((wear - 0.55f) * 5f));
        }

        private static Color Rgb(float r, float g, float b, float a) => new Color(r, g, b, Mathf.Clamp01(a));

        /// <summary>Szum fraktalny 0–1.</summary>
        internal static float Noise(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.5f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Mathf.PerlinNoise(x + i * 17.3f, y + i * 9.7f);
                total += amp;
                amp *= 0.5f;
                x *= 2f;
                y *= 2f;
            }
            return Mathf.Clamp01(sum / total);
        }

        private static Texture2D Texture(string name, int w, int h, Func<float, float, Color> pixel)
        {
            string path = $"{Folder}/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Kolory podajemy liniowo; PNG jest zapisywany w sRGB
                    Color c = pixel((x + 0.5f) / w, (y + 0.5f) / h);
                    float a = c.a;
                    c = c.gamma;
                    c.a = a;
                    pixels[y * w + x] = c;
                }
            tex.SetPixels(pixels);
            tex.Apply();
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = name == "T_Hazard" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ───────────── Materiały ─────────────

        private static Material Decal(string name, Texture2D texture, float smoothness, bool keepSpecular = false)
        {
            var mat = Lab01SceneBuilder.Materials.Get(name, Color.white, smoothness);
            mat.SetTexture("_BaseMap", texture);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_BlendModePreserveSpecular", keepSpecular ? 1f : 0f);
            mat.SetFloat("_SrcBlend", (float)(keepSpecular ? BlendMode.One : BlendMode.SrcAlpha));
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (keepSpecular) mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            else mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Transparent - 50; // przed hologramami i tekstami 3D
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Addytywny materiał cząsteczek (kurz, para).</summary>
        internal static Material Particle(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", SoftDot);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
