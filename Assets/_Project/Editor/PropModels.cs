using TMPro;
using UnityEngine;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Modele rekwizytów składane z <see cref="MeshKit"/>. Każdy model to 1–4 siatki (po jednej na materiał)
    /// i proste collidery – dużo detali bez setek obiektów w scenie.
    /// </summary>
    internal static class PropModels
    {
        private static readonly Quaternion AlongX = Quaternion.Euler(0, 0, 90f);
        private static readonly Quaternion AlongZ = Quaternion.Euler(90f, 0, 0);

        internal static Material DarkSteel => Materials.Get("M_DarkSteel", new Color(0.46f, 0.47f, 0.48f), 0.6f, metallic: 0.25f, textureSet: "Metal038");
        internal static Material Rust => Materials.Get("M_RustyPipe", new Color(0.42f, 0.27f, 0.18f), 0.35f, metallic: 0.25f, textureSet: "Metal038");
        internal static Material Rubber => Materials.Get("M_Rubber", new Color(0.04f, 0.04f, 0.04f), 0.25f);
        private static Material Fabric => Materials.Get("M_ChairFabric", new Color(0.13f, 0.14f, 0.16f), 0.15f);
        private static Material Label => Materials.Get("M_Paper", new Color(0.82f, 0.8f, 0.74f), 0.15f);

        private static BoxCollider Solid(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
            return c;
        }

        private static Vector2 V(float r, float y) => new Vector2(r, y);

        // ───────────── Butla z gazem ─────────────

        internal static void GasCylinder(Transform parent, Materials m, Vector3 floor, Material paint, string gas, TMP_FontAsset font)
        {
            var root = new GameObject("GasCylinder").transform;
            root.SetParent(parent, false);
            root.localPosition = floor;
            Solid(root.gameObject, new Vector3(0, 0.82f, 0), new Vector3(0.24f, 1.64f, 0.24f));

            new MeshKit().Lathe(Vector3.zero, new[]
            {
                V(0, 0.012f), V(0.1f, 0.012f), V(0.113f, 0.03f), V(0.115f, 0.06f), V(0.115f, 1.2f), V(0.112f, 1.27f),
                V(0.1f, 1.335f), V(0.078f, 1.385f), V(0.05f, 1.415f), V(0.036f, 1.435f), V(0.034f, 1.47f), V(0, 1.47f),
            }, segments: 32).Emit("Body", root, paint);

            // Zawór z pokrętłem, reduktor z manometrem, stopa
            new MeshKit().Cylinder(new Vector3(0, 1.49f, 0), 0.05f, 0.05f)
                .Cylinder(new Vector3(0, 1.545f, 0), 0.028f, 0.08f)
                .Cylinder(new Vector3(-0.045f, 1.53f, 0), 0.022f, 0.08f, AlongX)
                .Cylinder(new Vector3(-0.1f, 1.53f, 0), 0.055f, 0.05f, AlongX)
                .Cylinder(new Vector3(-0.1f, 1.585f, 0), 0.012f, 0.05f)
                .Emit("Valve", root, m.Steel);
            var dark = new MeshKit().Torus(new Vector3(0, 1.6f, 0), 0.036f, 0.012f)
                .Cylinder(new Vector3(0, 1.6f, 0), 0.02f, 0.016f)
                .Box(new Vector3(0, 1.6f, 0), new Vector3(0.07f, 0.007f, 0.009f), bevel: 0.002f)
                .Box(new Vector3(0, 1.6f, 0), new Vector3(0.009f, 0.007f, 0.07f), bevel: 0.002f)
                .Cylinder(new Vector3(-0.112f, 1.625f, 0), 0.058f, 0.022f, AlongX)
                .Cylinder(new Vector3(0, 0.02f, 0), 0.235f, 0.04f, bevel: 0.006f);
            dark.Emit("Valve_Dark", root, Rubber);
            new MeshKit().Cylinder(new Vector3(-0.1245f, 1.625f, 0), 0.047f, 0.002f, AlongX).Emit("Gauge", root, Label, false);

            LabPropsBuilder.WorldText("Gas_Name", root, new Vector3(-0.119f, 1.0f, 0), Quaternion.Euler(0, 90f, 0), new Vector2(0.12f, 0.1f),
                gas, new Color(0.75f, 0.74f, 0.7f, 0.85f), font, FontStyles.Bold);
        }

        // ───────────── Dewar ─────────────

        internal static void Dewar(Transform parent, Materials m, Vector3 floor)
        {
            var root = new GameObject("Dewar").transform;
            root.SetParent(parent, false);
            root.localPosition = floor;
            Solid(root.gameObject, new Vector3(0, 0.4f, 0), new Vector3(0.38f, 0.8f, 0.38f));

            new MeshKit().Lathe(Vector3.zero, new[]
                {
                    V(0, 0.07f), V(0.15f, 0.07f), V(0.178f, 0.1f), V(0.18f, 0.14f), V(0.18f, 0.44f), V(0.17f, 0.5f), V(0.14f, 0.555f),
                    V(0.095f, 0.59f), V(0.07f, 0.61f), V(0.065f, 0.68f), V(0.078f, 0.685f), V(0.078f, 0.7f), V(0, 0.7f),
                }, segments: 36)
                .Torus(new Vector3(0, 0.17f, 0), 0.181f, 0.012f, segments: 36)
                .Torus(new Vector3(0, 0.42f, 0), 0.181f, 0.012f, segments: 36)
                .Tube(MeshKit.Curve(5, new Vector3(0.13f, 0.54f, 0), new Vector3(0.185f, 0.6f, 0), new Vector3(0.15f, 0.68f, 0), new Vector3(0.07f, 0.665f, 0)), 0.009f)
                .Tube(MeshKit.Curve(5, new Vector3(-0.13f, 0.54f, 0), new Vector3(-0.185f, 0.6f, 0), new Vector3(-0.15f, 0.68f, 0), new Vector3(-0.07f, 0.665f, 0)), 0.009f)
                .Emit("Dewar_Body", root, m.Steel);

            var baseKit = new MeshKit().Cylinder(new Vector3(0, 0.055f, 0), 0.4f, 0.025f, bevel: 0.006f)
                .Lathe(Vector3.zero, new[] { V(0, 0.7f), V(0.085f, 0.7f), V(0.088f, 0.715f), V(0.08f, 0.745f), V(0.03f, 0.755f), V(0.025f, 0.785f), V(0, 0.79f) });
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Quaternion.Euler(0, 45f + i * 90f, 0) * new Vector3(0.16f, 0.022f, 0);
                baseKit.Cylinder(p, 0.044f, 0.02f, Quaternion.Euler(90f, i * 90f, 0));
            }
            baseKit.Emit("Dewar_Base", root, Rubber);

            // Zimna para spod korka, opadająca na podłogę
            var go = new GameObject("Dewar_Vapor");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, 0.72f, 0);
            Particles(go, GrimeKit.Particle("M_Vapor", new Color(0.7f, 0.85f, 1f, 0.035f)), 7f, 4f, new Vector2(0.12f, 0.32f), 60,
                shape => { shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.08f; shape.rotation = new Vector3(-90f, 0, 0); },
                new Vector3(0, -0.14f, 0.04f), 0.05f);
        }

        // ───────────── Gaśnica ─────────────

        internal static void Extinguisher(Transform parent, Materials m, Vector3 floor, Material red, TMP_FontAsset font)
        {
            var root = new GameObject("Extinguisher").transform;
            root.SetParent(parent, false);
            root.localPosition = floor;
            Solid(root.gameObject, new Vector3(0, 0.3f, 0), new Vector3(0.18f, 0.6f, 0.18f));

            new MeshKit().Lathe(Vector3.zero, new[]
            {
                V(0, 0.02f), V(0.07f, 0.02f), V(0.079f, 0.035f), V(0.08f, 0.38f), V(0.074f, 0.425f), V(0.055f, 0.46f), V(0.028f, 0.48f), V(0.026f, 0.5f), V(0, 0.5f),
            }, segments: 28).Emit("Body", root, red);
            new MeshKit().Cylinder(new Vector3(0, 0.515f, 0), 0.05f, 0.035f)
                .Box(new Vector3(0, 0.545f, -0.04f), new Vector3(0.024f, 0.012f, 0.13f), Quaternion.Euler(-10f, 0, 0))
                .Box(new Vector3(0, 0.575f, -0.045f), new Vector3(0.024f, 0.01f, 0.14f), Quaternion.Euler(-24f, 0, 0))
                .Emit("Handle", root, m.Steel);
            new MeshKit().Cylinder(new Vector3(0, 0.02f, 0), 0.165f, 0.035f, bevel: 0.006f)
                .Tube(MeshKit.Curve(6, new Vector3(0.025f, 0.52f, 0), new Vector3(0.11f, 0.5f, -0.01f), new Vector3(0.115f, 0.33f, -0.03f), new Vector3(0.095f, 0.17f, -0.04f)), 0.011f)
                .Lathe(new Vector3(0.095f, 0.08f, -0.04f), new[] { V(0, 0), V(0.024f, 0), V(0.014f, 0.09f), V(0, 0.09f) }, segments: 14)
                .Emit("Hose", root, Rubber);
            new MeshKit().Box(new Vector3(0, 0.25f, -0.079f), new Vector3(0.09f, 0.13f, 0.006f), bevel: 0.002f).Emit("Label", root, Label, false);
            LabPropsBuilder.WorldText("Label_Text", root, new Vector3(0, 0.25f, -0.084f), Quaternion.identity, new Vector2(0.08f, 0.1f),
                "GAŚNICA\nCO₂\nkontrola:\n03/12", new Color(0.12f, 0.1f, 0.1f), font, FontStyles.Bold);
        }

        // ───────────── Krzesło ─────────────

        internal static Transform Chair(Transform parent, Materials m)
        {
            var root = new GameObject("Chair").transform;
            root.SetParent(parent, false);
            Solid(root.gameObject, new Vector3(0, 0.46f, 0), new Vector3(0.48f, 0.12f, 0.48f));
            Solid(root.gameObject, new Vector3(0, 0.82f, -0.23f), new Vector3(0.44f, 0.5f, 0.09f));
            Solid(root.gameObject, new Vector3(0, 0.2f, 0), new Vector3(0.3f, 0.4f, 0.3f));

            new MeshKit().Box(new Vector3(0, 0.485f, 0.01f), new Vector3(0.48f, 0.075f, 0.47f), bevel: 0.03f)
                .Box(new Vector3(0, 0.7f, -0.215f), new Vector3(0.42f, 0.24f, 0.065f), Quaternion.Euler(-6f, 0, 0), 0.028f)
                .Box(new Vector3(0, 0.945f, -0.245f), new Vector3(0.4f, 0.25f, 0.06f), Quaternion.Euler(-9f, 0, 0), 0.026f)
                .Emit("Cushions", root, Fabric);

            var frame = new MeshKit().Box(new Vector3(0, 0.44f, 0), new Vector3(0.36f, 0.02f, 0.36f), bevel: 0.006f)
                .Tube(MeshKit.Curve(6, new Vector3(0, 0.43f, -0.1f), new Vector3(0, 0.44f, -0.26f), new Vector3(0, 0.62f, -0.275f), new Vector3(0, 1f, -0.29f)), 0.014f)
                .Cylinder(new Vector3(0, 0.1f, 0), 0.075f, 0.09f);
            foreach (float x in new[] { -0.265f, 0.265f })
            {
                frame.Tube(MeshKit.Curve(5, new Vector3(x * 0.7f, 0.44f, 0.02f), new Vector3(x, 0.47f, 0.02f), new Vector3(x, 0.68f, 0.03f)), 0.012f);
                frame.Box(new Vector3(x, 0.695f, 0.02f), new Vector3(0.055f, 0.028f, 0.25f), bevel: 0.011f);
            }
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0, i * 72f, 0);
                frame.Box(q * new Vector3(0, 0.082f, 0.155f), new Vector3(0.042f, 0.026f, 0.3f), q * Quaternion.Euler(6f, 0, 0), 0.008f);
                frame.Cylinder(q * new Vector3(0.012f, 0.028f, 0.295f), 0.054f, 0.018f, q * AlongX, 16);
                frame.Cylinder(q * new Vector3(-0.012f, 0.028f, 0.295f), 0.054f, 0.018f, q * AlongX, 16);
            }
            frame.Emit("Frame", root, m.Plastic);
            new MeshKit().Cylinder(new Vector3(0, 0.28f, 0), 0.034f, 0.3f).Cylinder(new Vector3(0, 0.2f, 0), 0.05f, 0.14f).Emit("Piston", root, m.Steel);
            return root;
        }

        // ───────────── Szafa serwerowa ─────────────

        /// <summary>Obudowa szafy; front w x = −1,7 (świat). Panele i diody dokłada <see cref="LabPropsBuilder"/>.</summary>
        internal static void ServerRackShell(Transform rack, Materials m)
        {
            const float x0 = -2.48f, x1 = -1.7f, z0 = -2.65f, z1 = -2.05f, h = 2f;
            float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
            Solid(rack.gameObject, new Vector3(cx, h / 2f, cz), new Vector3(x1 - x0, h, z1 - z0));

            var shell = new MeshKit(1.2f);
            foreach (float z in new[] { z0 + 0.0125f, z1 - 0.0125f })
            {
                shell.Box(new Vector3(cx, h / 2f, z), new Vector3(x1 - x0, h, 0.025f));
                shell.Box(new Vector3(x1 - 0.02f, h / 2f, z), new Vector3(0.05f, h, 0.035f), bevel: 0.008f);
                // Przetłoczenia na bokach
                float outside = z < cz ? z - 0.013f : z + 0.013f;
                foreach (float y in new[] { 0.55f, 1.4f })
                    shell.Box(new Vector3(cx - 0.02f, y, outside), new Vector3(0.56f, 0.68f, 0.012f), bevel: 0.006f);
            }
            shell.Box(new Vector3(cx, h - 0.015f, cz), new Vector3(x1 - x0, 0.03f, z1 - z0));
            shell.Box(new Vector3(cx, 0.06f, cz), new Vector3(x1 - x0 - 0.04f, 0.12f, z1 - z0));
            shell.Box(new Vector3(x0 + 0.01f, h / 2f, cz), new Vector3(0.02f, h, z1 - z0));
            shell.Emit("Rack_Shell", rack, DarkSteel);

            // Wnętrze i wiązka kabli do sufitu
            new MeshKit().Box(new Vector3(cx - 0.02f, h / 2f, cz), new Vector3(0.6f, 1.8f, 0.54f)).Emit("Rack_Inside", rack, Rubber);
            var cables = new MeshKit();
            for (int i = 0; i < 7; i++)
            {
                float z = cz - 0.12f + i * 0.04f, x = cx - 0.1f + (i % 3) * 0.05f;
                cables.Tube(MeshKit.Curve(6, new Vector3(x, h - 0.02f, z), new Vector3(x + 0.03f, h + 0.2f, z + 0.02f * (i % 2)),
                    new Vector3(cx - 0.06f + 0.012f * i, 2.45f, cz + 0.01f * i), new Vector3(cx - 0.06f + 0.012f * i, Height, cz)), 0.009f);
            }
            cables.Emit("Rack_Cables", rack, Rubber);
        }

        /// <summary>Front jednego modułu 19": panel, uchwyty, szczeliny wentylacyjne, kieszenie dysków.</summary>
        internal static void RackUnit(MeshKit plate, MeshKit detail, float y, int unit, System.Random rng)
        {
            const float x = -1.705f, z = -2.35f;
            float pull = unit == 4 ? 0.09f : 0f; // jeden moduł wysunięty
            plate.Box(new Vector3(x - 0.06f + pull, y, z), new Vector3(0.14f, 0.185f, 0.49f), bevel: 0.004f);
            float front = x + 0.01f + pull;
            foreach (float side in new[] { -0.215f, 0.215f })
                detail.Tube(new[]
                {
                    new Vector3(front, y - 0.055f, z + side), new Vector3(front + 0.022f, y - 0.05f, z + side),
                    new Vector3(front + 0.022f, y + 0.05f, z + side), new Vector3(front, y + 0.055f, z + side),
                }, 0.004f, 6);
            if (unit % 2 == 0)
                for (int i = 0; i < 6; i++) // kieszenie dysków
                    detail.Box(new Vector3(front + 0.002f, y - 0.03f, z - 0.15f + i * 0.055f), new Vector3(0.012f, 0.08f, 0.048f), bevel: 0.003f);
            else
                for (int i = 0; i < 14; i++) // kratka wentylatora
                    detail.Box(new Vector3(front, y - 0.03f, z - 0.03f + i * 0.015f), new Vector3(0.006f, 0.075f, 0.005f), bevel: 0.001f);
            if (rng.NextDouble() < 0.6)
                detail.Tube(MeshKit.Hang(new Vector3(front, y + 0.02f, z - 0.05f), new Vector3(front, y - 0.2f, z + 0.12f), 0.03f, 8), 0.005f, 6);
        }

        // ───────────── Regał: detale ─────────────

        internal static void Binder(Transform parent, Vector3 center, Vector3 size, Material cover)
        {
            float front = center.x + size.x / 2f;
            var kit = new MeshKit().Box(center, size, bevel: 0.006f);
            kit.Emit("Binder", parent, cover);
            new MeshKit().Box(new Vector3(front + 0.0005f, center.y + 0.03f, center.z), new Vector3(0.002f, 0.1f, size.z * 0.68f), bevel: 0.0005f)
                .Emit("Binder_Label", parent, Label, false);
        }

        internal static void Bottle(Transform parent, Vector3 bottom, float d, float h, Material glass)
        {
            float r = d / 2f;
            new MeshKit().Lathe(bottom, new[]
            {
                V(0, 0.001f), V(r * 0.9f, 0.001f), V(r, 0.006f), V(r, h * 0.62f), V(r * 0.93f, h * 0.7f), V(r * 0.6f, h * 0.8f),
                V(r * 0.38f, h * 0.86f), V(r * 0.36f, h), V(0, h),
            }, segments: 18).Emit("Bottle", parent, glass);
            new MeshKit().Cylinder(bottom + Vector3.up * (h + 0.008f), r * 0.95f, 0.028f, segments: 14).Emit("Bottle_Cap", parent, Rubber);
            new MeshKit().Lathe(bottom, new[] { V(r + 0.0008f, h * 0.18f), V(r + 0.0008f, h * 0.5f) }, segments: 18).Emit("Bottle_Label", parent, Label, false);
        }

        internal static void Carton(Transform parent, Vector3 center, Vector3 size, float yaw, Material cardboard)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var top = center + Vector3.up * size.y / 2f;
            new MeshKit().Box(center, size, q, 0.004f)
                .Box(top + q * new Vector3(-size.x * 0.26f, 0.002f, 0), new Vector3(size.x * 0.48f, 0.004f, size.z * 0.99f), q, 0.001f)
                .Box(top + q * new Vector3(size.x * 0.26f, 0.004f, 0), new Vector3(size.x * 0.48f, 0.004f, size.z * 0.99f), q * Quaternion.Euler(0, 0, 3f), 0.001f)
                .Emit("CardboardBox", parent, cardboard);
            new MeshKit().Box(center + q * new Vector3(size.x / 2f + 0.001f, size.y * 0.12f, size.z * 0.15f), new Vector3(0.002f, Mathf.Min(0.07f, size.y * 0.4f), size.z * 0.4f), q, 0.0005f)
                .Emit("Carton_Label", parent, Label, false);
        }

        // ───────────── Świetlówka ─────────────

        /// <summary>Oprawa z dwiema świetlówkami w drucianej osłonie. Zwraca świecące rury (steruje nimi LightFlicker).</summary>
        internal static GameObject CeilingFixture(string name, Materials m, float z, float tilt)
        {
            var root = new GameObject($"CeilingLamp_{name}").transform;
            root.position = new Vector3(0, Height, z);
            // Przechylona oprawa wisi na jednym końcu
            root.rotation = Quaternion.Euler(0, 0, tilt);
            if (tilt != 0f) root.position += Vector3.down * (0.66f * Mathf.Sin(Mathf.Abs(tilt) * Mathf.Deg2Rad));

            var housing = new MeshKit(1.2f).Box(new Vector3(0, -0.022f, 0), new Vector3(1.32f, 0.044f, 0.2f), bevel: 0.006f);
            foreach (float s in new[] { -1f, 1f })
            {
                housing.Box(new Vector3(0, -0.05f, s * 0.105f), new Vector3(1.32f, 0.05f, 0.006f), Quaternion.Euler(s * -28f, 0, 0), 0.002f);
                housing.Box(new Vector3(s * 0.645f, -0.062f, 0), new Vector3(0.03f, 0.06f, 0.18f), bevel: 0.006f);
            }
            housing.Emit("Housing", root, DarkSteel, false);

            var cage = new MeshKit();
            for (int i = 0; i < 9; i++)
            {
                float x = -0.56f + i * 0.14f;
                cage.Tube(new[] { new Vector3(x, -0.03f, -0.115f), new Vector3(x, -0.1f, -0.085f), new Vector3(x, -0.112f, 0), new Vector3(x, -0.1f, 0.085f), new Vector3(x, -0.03f, 0.115f) }, 0.0028f, 5);
            }
            foreach (float cz in new[] { -0.085f, 0f, 0.085f })
                cage.Tube(new[] { new Vector3(-0.63f, cz == 0 ? -0.112f : -0.1f, cz), new Vector3(0.63f, cz == 0 ? -0.112f : -0.1f, cz) }, 0.0028f, 5);
            cage.Emit("Cage", root, m.Steel, false);

            if (tilt != 0f)
            {
                float low = tilt > 0 ? -0.55f : 0.55f, rise = 1.2f * Mathf.Sin(Mathf.Abs(tilt) * Mathf.Deg2Rad);
                new MeshKit().Tube(MeshKit.Curve(6, new Vector3(low, 0, 0.02f), new Vector3(low * 0.92f, rise * 0.55f, 0.05f), new Vector3(low * 1.05f, rise, 0)), 0.006f)
                    .Tube(MeshKit.Curve(6, new Vector3(low * 1.05f, 0, -0.03f), new Vector3(low * 1.1f, rise * 0.4f, -0.06f), new Vector3(low * 1.02f, rise, -0.02f)), 0.005f)
                    .Emit("LooseWires", root, Rubber, false);
            }

            return new MeshKit().Cylinder(new Vector3(0, -0.068f, -0.045f), 0.028f, 1.24f, AlongX, 14)
                .Cylinder(new Vector3(0, -0.068f, 0.045f), 0.028f, 1.24f, AlongX, 14)
                .Emit("Tubes", root, m.LampWhite, false);
        }

        // ───────────── Drzwi ─────────────

        /// <summary>Detale skrzydła (jadą razem z nim) i stalowa ościeżnica od strony pokoju.</summary>
        internal static void DoorDetails(Transform door, Materials m, string number, TMP_FontAsset font)
        {
            float z = Depth / 2f + WallThickness / 2f, front = z - 0.04f; // przednia powierzchnia skrzydła
            float w = DoorWidth - 0.05f, h = DoorHeight - 0.02f;

            var ribs = new MeshKit(1.2f);
            foreach (float x in new[] { -w / 2f + 0.05f, w / 2f - 0.05f }) ribs.Box(new Vector3(x, h / 2f, front - 0.012f), new Vector3(0.1f, h, 0.03f), bevel: 0.008f);
            foreach (float y in new[] { 0.06f, 0.62f, 1.18f, h - 0.06f }) ribs.Box(new Vector3(0, y, front - 0.012f), new Vector3(w, 0.11f, 0.03f), bevel: 0.008f);
            ribs.Box(new Vector3(0, 0.9f, front - 0.004f), new Vector3(w - 0.24f, 0.4f, 0.016f), bevel: 0.007f);
            ribs.Box(new Vector3(0, 0.34f, front - 0.004f), new Vector3(w - 0.24f, 0.38f, 0.016f), bevel: 0.007f);
            for (int i = 0; i < 6; i++) // śruby na słupkach
                foreach (float x in new[] { -w / 2f + 0.05f, w / 2f - 0.05f })
                    ribs.Cylinder(new Vector3(x, 0.2f + i * 0.34f, front - 0.028f), 0.024f, 0.01f, AlongZ, 8);
            Attach(ribs.Emit("Door_Ribs", null, DarkSteel), door);

            // Wizjer: rama i ciemna, lekko czerwona szyba – za drzwiami coś świeci
            var glass = Materials.Get("M_DoorGlass", new Color(0.02f, 0.01f, 0.01f), 0.95f, emission: new Color(0.16f, 0.012f, 0.006f));
            Attach(new MeshKit().Box(new Vector3(0, 1.6f, front - 0.006f), new Vector3(0.34f, 0.2f, 0.012f)).Emit("Door_Window", null, glass, false), door);
            var frame = new MeshKit();
            foreach (float s in new[] { -1f, 1f })
            {
                frame.Box(new Vector3(0, 1.6f + s * 0.115f, front - 0.018f), new Vector3(0.44f, 0.05f, 0.036f), bevel: 0.01f);
                frame.Box(new Vector3(s * 0.195f, 1.6f, front - 0.018f), new Vector3(0.05f, 0.26f, 0.036f), bevel: 0.01f);
                frame.Box(new Vector3(s * 0.06f, 1.6f, front - 0.018f), new Vector3(0.012f, 0.2f, 0.012f), bevel: 0.003f);
            }
            // Uchwyt
            frame.Tube(new[] { new Vector3(-0.36f, 0.86f, front), new Vector3(-0.36f, 0.88f, front - 0.045f), new Vector3(-0.36f, 1.1f, front - 0.045f), new Vector3(-0.36f, 1.12f, front) }, 0.011f);
            Attach(frame.Emit("Door_Frame", null, m.Steel), door);

            foreach (float y in new[] { 0.62f, 1.18f })
                Attach(HazardStrip("Door_Hazard", null, new Vector3(0, y, front - 0.0285f), Quaternion.identity, w - 0.22f, 0.07f), door);
            var text = LabPropsBuilder.WorldText("Door_Number", null, new Vector3(0.12f, 0.9f, front - 0.0135f), Quaternion.identity, new Vector2(0.5f, 0.26f),
                number, new Color(0.62f, 0.6f, 0.54f, 0.75f), font, FontStyles.Bold);
            Attach(text.gameObject, door);

            // Ościeżnica (poza światłem przejścia)
            float face = Depth / 2f;
            var jamb = new MeshKit(1.2f);
            foreach (float s in new[] { -1f, 1f }) jamb.Box(new Vector3(s * (DoorWidth / 2f + 0.06f), DoorHeight / 2f + 0.05f, face - 0.012f), new Vector3(0.12f, DoorHeight + 0.1f, 0.05f), bevel: 0.01f);
            jamb.Box(new Vector3(0, DoorHeight + 0.05f, face - 0.016f), new Vector3(DoorWidth + 0.26f, 0.1f, 0.06f), bevel: 0.012f);
            jamb.Box(new Vector3(0, 0.004f, face + 0.05f), new Vector3(DoorWidth, 0.008f, 0.16f), bevel: 0.003f);
            jamb.Emit("Door_Jamb", null, m.Metal);

            // Obudowa lampki statusu z daszkiem
            float lampY = DoorHeight + 0.2f, lampZ = z - 0.12f;
            new MeshKit().Box(new Vector3(0, lampY + 0.055f, lampZ), new Vector3(0.26f, 0.02f, 0.09f), Quaternion.Euler(-12f, 0, 0))
                .Box(new Vector3(-0.115f, lampY, lampZ + 0.01f), new Vector3(0.016f, 0.1f, 0.06f))
                .Box(new Vector3(0.115f, lampY, lampZ + 0.01f), new Vector3(0.016f, 0.1f, 0.06f))
                .Emit("Door_LampHood", null, DarkSteel, false);
        }

        private static void Attach(GameObject go, Transform door) => go.transform.SetParent(door, true); // zachowuje wymiary mimo skali skrzydła

        internal static GameObject HazardStrip(string name, Transform parent, Vector3 position, Quaternion rotation, float width, float height)
        {
            var go = GrimeKit.Place(name, parent, position, rotation, new Vector2(width, height), GrimeKit.Hazard);
            // Stała szerokość pasów niezależnie od długości (tekstura 8:1)
            var filter = go.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.name = name + "_Mesh";
            var uv = mesh.uv;
            for (int i = 0; i < uv.Length; i++) uv[i].x *= width / (height * 8f);
            mesh.uv = uv;
            filter.sharedMesh = mesh;
            return go;
        }

        // ───────────── Rama ekranu ─────────────

        /// <summary>
        /// Stalowa rama ze śrubami, uchwyty i przewód do sufitu wokół ekranu ściennego.
        /// <paramref name="toRoom"/> = +1, gdy pokój jest w lokalnym +z, −1 gdy w −z.
        /// </summary>
        internal static void ScreenFrame(Transform parent, Vector3 center, Vector2 size, float toRoom, float ceilingY, Materials m)
        {
            const float bar = 0.05f, depth = 0.085f;
            float w = size.x / 2f, h = size.y / 2f, z = center.z + toRoom * 0.012f;
            var kit = new MeshKit(1.2f);
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Box(new Vector3(center.x + s * w, center.y, z), new Vector3(bar, size.y + bar, depth), bevel: 0.01f);
                kit.Box(new Vector3(center.x, center.y + s * h, z), new Vector3(size.x + bar, bar, depth), bevel: 0.01f);
                foreach (float t in new[] { -1f, 1f })
                {
                    kit.Box(new Vector3(center.x + s * w, center.y + t * h, z + toRoom * 0.006f), new Vector3(0.1f, 0.1f, depth), bevel: 0.012f);
                    kit.Cylinder(new Vector3(center.x + s * w, center.y + t * h, z + toRoom * (depth / 2f + 0.009f)), 0.028f, 0.012f, AlongZ, 6);
                }
            }
            kit.Emit("Screen_Frame", parent, DarkSteel);

            float top = center.y + h, x = center.x + w * 0.55f, wall = center.z;
            new MeshKit().Tube(new[] { new Vector3(x, top, wall), new Vector3(x, ceilingY, wall) }, 0.014f)
                .Tube(MeshKit.Curve(6, new Vector3(x - 0.09f, top, wall), new Vector3(x - 0.12f, (top + ceilingY) / 2f, wall + toRoom * 0.03f), new Vector3(x - 0.05f, ceilingY, wall)), 0.009f)
                .Emit("Screen_Conduit", parent, Rubber);
        }

        // ───────────── Cząsteczki ─────────────

        internal static void Particles(GameObject go, Material material, float rate, float lifetime, Vector2 size, int max,
            System.Action<ParticleSystem.ShapeModule> configureShape, Vector3 velocity, float noise)
        {
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            configureShape(ps.shape);
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = velocity.x;
            v.y = velocity.y;
            v.z = velocity.z;
            if (noise > 0f)
            {
                var n = ps.noise;
                n.enabled = true;
                n.strength = noise;
                n.frequency = 0.4f;
                n.scrollSpeed = 0.1f;
            }
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
