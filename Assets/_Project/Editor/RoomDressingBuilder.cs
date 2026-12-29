using TMPro;
using UnityEngine;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Wystrój, który robi z pudełka opuszczone laboratorium: belki, rury i korytko kablowe pod sufitem, cokoły,
    /// kratka wentylacyjna, skrzynka elektryczna, grzejnik, zacieki, kałuża z kapiącą wodą i kurz w powietrzu.
    /// Im dalsza komora, tym brudniej.
    /// </summary>
    internal static class RoomDressingBuilder
    {
        private static readonly Quaternion FaceNorth = Quaternion.identity;               // naklejka na ścianie północnej
        private static readonly Quaternion FaceSouth = Quaternion.Euler(0, 180f, 0);
        private static readonly Quaternion FaceEast = Quaternion.Euler(0, 90f, 0);
        private static readonly Quaternion FaceWest = Quaternion.Euler(0, -90f, 0);
        private static readonly Quaternion OnFloor = Quaternion.Euler(90f, 0, 0);

        internal static void Build(Materials m, LabConfig config, int lab, TMP_FontAsset font)
        {
            var root = new GameObject("RoomDressing").transform;
            var rng = new System.Random(5000 + lab);

            Structure(root, m);
            Pipes(root, m);
            CableTray(root, m, rng);
            Vent(root, m);
            PowerBox(root, m, font);
            // Grzejnik pod ścianą wschodnią – chyba że siedzi tam ciało
            if (config.Body == null || config.Body.Position.x < 0f) Radiator(root);
            Grime(root, lab, rng);
            Dust(root);
        }

        private static void Structure(Transform root, Materials m)
        {
            float w = Width / 2f, d = Depth / 2f;
            var beams = new MeshKit(1.2f);
            foreach (float z in new[] { -0.25f, 2.35f })
            {
                // Dwuteownik
                beams.Box(new Vector3(0, Height - 0.008f, z), new Vector3(Width, 0.016f, 0.14f), bevel: 0.003f);
                beams.Box(new Vector3(0, Height - 0.09f, z), new Vector3(Width, 0.15f, 0.014f), bevel: 0.003f);
                beams.Box(new Vector3(0, Height - 0.17f, z), new Vector3(Width, 0.016f, 0.14f), bevel: 0.003f);
            }
            beams.Emit("Beams", root, PropModels.Rust);

            var skirting = new MeshKit(1.2f);
            skirting.Box(new Vector3(0, 0.06f, -d + 0.01f), new Vector3(Width, 0.12f, 0.02f));
            foreach (float s in new[] { -1f, 1f })
            {
                skirting.Box(new Vector3(s * (w - 0.01f), 0.06f, 0), new Vector3(0.02f, 0.12f, Depth));
                float inner = DoorWidth / 2f + 0.12f;
                skirting.Box(new Vector3(s * (inner + w) / 2f, 0.06f, d - 0.01f), new Vector3(w - inner, 0.12f, 0.02f));
            }
            skirting.Emit("Skirting", root, PropModels.DarkSteel);
        }

        private static void Pipes(Transform root, Materials m)
        {
            float d = Depth / 2f;
            const float x1 = -2.36f, x2 = -2.2f, y1 = 2.6f, y2 = 2.63f;
            var rust = new MeshKit().Tube(new[] { new Vector3(x1, y1, -d), new Vector3(x1, y1, d - 0.16f) }, 0.05f, 16);
            // Zejście w rogu północno-zachodnim aż do podłogi
            rust.Tube(MeshKit.Curve(8, new Vector3(x1, y1, d - 0.17f), new Vector3(x1, y1 - 0.02f, d - 0.1f), new Vector3(x1, y1 - 0.1f, d - 0.08f)), 0.05f, 16);
            rust.Tube(new[] { new Vector3(x1, y1 - 0.09f, d - 0.08f), new Vector3(x1, 0, d - 0.08f) }, 0.05f, 16);
            foreach (float z in new[] { -1.4f, 0.55f, 2.1f })
                rust.Cylinder(new Vector3(x1, y1, z), 0.15f, 0.018f, OnFloor).Cylinder(new Vector3(x1, y1, z + 0.022f), 0.15f, 0.018f, OnFloor);
            foreach (float y in new[] { 0.35f, 1.7f }) rust.Cylinder(new Vector3(x1, y, d - 0.08f), 0.15f, 0.03f);
            rust.Emit("Pipe_Rusty", root, PropModels.Rust);

            var steel = new MeshKit().Tube(new[] { new Vector3(x2, y2, -d), new Vector3(x2, y2, d) }, 0.026f, 12);
            // Zawór na cienkiej rurze
            steel.Cylinder(new Vector3(x2, y2, 0.9f), 0.075f, 0.12f, OnFloor).Cylinder(new Vector3(x2, y2 - 0.07f, 0.9f), 0.022f, 0.1f);
            for (int i = 0; i < 5; i++) // obejmy
                steel.Box(new Vector3(-2.3f, Height - 0.07f, -2.5f + i * 1.25f), new Vector3(0.3f, 0.02f, 0.03f)).Box(new Vector3(-2.27f, Height - 0.035f, -2.5f + i * 1.25f), new Vector3(0.02f, 0.07f, 0.02f));
            steel.Emit("Pipe_Steel", root, m.Steel);

            var red = Materials.Get("M_PaintRed", new Color(0.62f, 0.06f, 0.04f), 0.6f, metallic: 0.2f);
            new MeshKit().Torus(new Vector3(x2, y2 - 0.12f, 0.9f), 0.06f, 0.014f)
                .Box(new Vector3(x2, y2 - 0.12f, 0.9f), new Vector3(0.11f, 0.008f, 0.012f)).Box(new Vector3(x2, y2 - 0.12f, 0.9f), new Vector3(0.012f, 0.008f, 0.11f))
                .Emit("Valve_Wheel", root, red);
        }

        private static void CableTray(Transform root, Materials m, System.Random rng)
        {
            float d = Depth / 2f;
            const float x = 2.27f, y = 2.58f, half = 0.11f;
            var tray = new MeshKit(1.2f);
            foreach (float s in new[] { -1f, 1f }) tray.Box(new Vector3(x + s * half, y + 0.02f, 0), new Vector3(0.008f, 0.05f, Depth), bevel: 0.002f);
            for (int i = 0; i < 24; i++) tray.Box(new Vector3(x, y, -d + 0.125f + i * 0.25f), new Vector3(half * 2f, 0.008f, 0.025f), bevel: 0.002f);
            for (int i = 0; i < 4; i++) tray.Box(new Vector3(x + half, (y + Height) / 2f, -2.2f + i * 1.45f), new Vector3(0.02f, Height - y, 0.02f));
            tray.Emit("CableTray", root, m.Metal);

            var cables = new MeshKit();
            for (int i = 0; i < 6; i++)
            {
                var points = new Vector3[9];
                for (int k = 0; k < points.Length; k++)
                    points[k] = new Vector3(x - 0.075f + i * 0.03f + 0.018f * (float)(rng.NextDouble() - 0.5), y + 0.016f + 0.006f * (i % 2), -d + k * Depth / 8f);
                cables.Tube(MeshKit.Curve(3, points), 0.008f + 0.003f * (i % 3), 6);
            }
            // Kable wyrwane z korytka – zwisają w pokoju
            for (int i = 0; i < 3; i++)
            {
                float z = -0.7f + (float)rng.NextDouble() * 2.6f, len = 0.3f + (float)rng.NextDouble() * 0.4f;
                cables.Tube(MeshKit.Hang(new Vector3(x - half, y + 0.02f, z), new Vector3(x - half - 0.03f, y + 0.02f, z + 0.5f), 0.1f + len * 0.35f), 0.008f, 6);
                cables.Tube(MeshKit.Curve(5, new Vector3(x - half, y + 0.03f, z + 0.2f), new Vector3(x - half - 0.06f, y - len * 0.4f, z + 0.22f), new Vector3(x - half - 0.03f, y - len, z + 0.17f)), 0.007f, 6);
            }
            cables.Emit("LooseCables", root, PropModels.Rubber);
        }

        private static void Vent(Transform root, Materials m)
        {
            float x = Width / 2f;
            var c = new Vector3(x, 2.25f, 0.25f);
            new MeshKit().Box(c + Vector3.left * 0.004f, new Vector3(0.006f, 0.32f, 0.56f)).Emit("Vent_Dark", root, PropModels.Rubber, false);
            var kit = new MeshKit(1.2f);
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Box(c + new Vector3(-0.012f, s * 0.17f, 0), new Vector3(0.03f, 0.035f, 0.63f), bevel: 0.006f);
                kit.Box(c + new Vector3(-0.012f, 0, s * 0.295f), new Vector3(0.03f, 0.36f, 0.035f), bevel: 0.006f);
            }
            for (int i = 0; i < 9; i++)
            {
                // Jedna wyłamana żaluzja
                var tilt = i == 3 ? Quaternion.Euler(14f, 0, -20f) : Quaternion.Euler(0, 0, 35f);
                kit.Box(c + new Vector3(-0.014f, -0.135f + i * 0.034f, 0), new Vector3(0.03f, 0.003f, 0.56f), tilt, 0.001f);
            }
            kit.Emit("Vent_Grille", root, m.Metal);
        }

        private static void PowerBox(Transform root, Materials m, TMP_FontAsset font)
        {
            var c = new Vector3(2.02f, 1.4f, Depth / 2f - 0.07f);
            float front = c.z - 0.07f;
            new MeshKit(1.2f).Box(c, new Vector3(0.42f, 0.58f, 0.14f), bevel: 0.01f)
                .Box(new Vector3(c.x, c.y, front - 0.006f), new Vector3(0.38f, 0.54f, 0.014f), bevel: 0.006f)
                .Emit("PowerBox", root, PropModels.DarkSteel);
            new MeshKit().Tube(new[] { new Vector3(c.x - 0.1f, c.y + 0.29f, c.z), new Vector3(c.x - 0.1f, Height, c.z) }, 0.016f)
                .Tube(new[] { new Vector3(c.x + 0.06f, c.y + 0.29f, c.z), new Vector3(c.x + 0.06f, Height, c.z) }, 0.022f)
                .Tube(new[] { new Vector3(c.x + 0.1f, c.y - 0.29f, c.z), new Vector3(c.x + 0.1f, 0.1f, c.z) }, 0.012f)
                .Cylinder(new Vector3(c.x + 0.15f, c.y, front - 0.02f), 0.026f, 0.02f, OnFloor)
                .Emit("PowerBox_Conduit", root, m.Steel);
            var yellow = Materials.Get("M_SignYellow", new Color(0.85f, 0.68f, 0.08f), 0.4f);
            new MeshKit().Box(new Vector3(c.x - 0.03f, c.y + 0.1f, front - 0.014f), new Vector3(0.17f, 0.13f, 0.003f), bevel: 0.001f).Emit("PowerBox_Sign", root, yellow, false);
            LabPropsBuilder.WorldText("PowerBox_Text", root, new Vector3(c.x - 0.03f, c.y + 0.1f, front - 0.0165f), Quaternion.identity, new Vector2(0.15f, 0.11f),
                "NIE\nDOTYKAĆ\n400 V", Color.black, font, FontStyles.Bold);
        }

        private static void Radiator(Transform root)
        {
            var paint = Materials.Get("M_Radiator", new Color(0.42f, 0.4f, 0.35f), 0.4f, metallic: 0.1f, textureSet: "Metal038");
            var kit = new MeshKit(1.2f);
            float x = Width / 2f - 0.12f;
            const float z0 = -0.15f;
            for (int i = 0; i < 12; i++)
                foreach (float dx in new[] { -0.035f, 0.035f })
                    kit.Box(new Vector3(x + dx, 0.42f, z0 + i * 0.07f), new Vector3(0.05f, 0.56f, 0.045f), bevel: 0.02f);
            foreach (float y in new[] { 0.2f, 0.64f }) kit.Cylinder(new Vector3(x, y, z0 + 0.385f), 0.045f, 0.92f, OnFloor);
            kit.Tube(new[] { new Vector3(x, 0.2f, z0 + 0.84f), new Vector3(x, 0.2f, z0 + 0.92f), new Vector3(x, 0, z0 + 0.93f) }, 0.014f);
            var go = kit.Emit("Radiator", root, paint);
            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(x, 0.36f, z0 + 0.385f);
            collider.size = new Vector3(0.16f, 0.72f, 0.9f);
        }

        // ───────────── Brud ─────────────

        private static void Grime(Transform root, int lab, System.Random rng)
        {
            var grime = new GameObject("Grime").transform;
            grime.SetParent(root, false);
            float w = Width / 2f, d = Depth / 2f;
            const float gap = 0.004f; // przed ścianą, bez migotania
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            // Brud wzdłuż podłogi i sufitu
            void Edges(string name, Vector3 center, Quaternion q, float length)
            {
                GrimeKit.Place(name, grime, new Vector3(center.x, 0.45f, center.z), q, new Vector2(length, 0.9f), GrimeKit.Edge);
                GrimeKit.Place(name + "_Top", grime, new Vector3(center.x, Height - 0.3f, center.z), q * Quaternion.Euler(0, 0, 180f), new Vector2(length, 0.6f), GrimeKit.Edge);
            }
            Edges("Edge_S", new Vector3(0, 0, -d + gap), FaceSouth, Width);
            Edges("Edge_E", new Vector3(w - gap, 0, 0), FaceEast, Depth);
            Edges("Edge_W", new Vector3(-w + gap, 0, 0), FaceWest, Depth);
            float side = w - DoorWidth / 2f - 0.12f;
            foreach (float s in new[] { -1f, 1f }) Edges("Edge_N", new Vector3(s * (w - side / 2f), 0, d - gap), FaceNorth, side);

            // Zacieki
            int leaks = 4 + lab;
            for (int i = 0; i < leaks; i++)
            {
                var size = new Vector2(R(0.5f, 1.2f), R(1f, 2.1f));
                float y = Height - size.y / 2f - 0.02f, z = R(-2.2f, 2.2f), off = gap + 0.001f * (i + 1);
                if (i % 3 == 0) GrimeKit.Place("Leak", grime, new Vector3(-w + off, y, z), FaceWest, size, GrimeKit.Leak);
                else if (i % 3 == 1) GrimeKit.Place("Leak", grime, new Vector3(w - off, y, z), FaceEast, size, GrimeKit.Leak);
                else GrimeKit.Place("Leak", grime, new Vector3(R(-1.8f, 1.8f), y, -d + off), FaceSouth, size, GrimeKit.Leak);
            }
            GrimeKit.Place("Leak_Vent", grime, new Vector3(w - gap, 1.55f, 0.25f), FaceEast, new Vector2(0.6f, 1.05f), GrimeKit.Leak);

            // Plamy na podłodze i suficie
            for (int i = 0; i < 4 + lab; i++)
                GrimeKit.Place("Stain", grime, new Vector3(R(-2f, 2f), 0.0008f + i * 0.0001f, R(-2.4f, 2.6f)), OnFloor * Quaternion.Euler(0, 0, R(0, 360)), Vector2.one * R(0.7f, 1.8f), GrimeKit.Stain);
            for (int i = 0; i < 3; i++)
                GrimeKit.Place("Stain_Ceiling", grime, new Vector3(R(-2f, 2f), Height - gap, R(-2.4f, 2.4f)), Quaternion.Euler(-90f, 0, R(0, 360)), Vector2.one * R(1f, 2.2f), GrimeKit.Stain);

            // Kałuża pod nieszczelnym kołnierzem rury i druga na środku
            GrimeKit.Place("Puddle", grime, new Vector3(-1.75f, 0.002f, 0.75f), OnFloor, new Vector2(1.3f, 1.1f), GrimeKit.Puddle);
            GrimeKit.Place("Puddle", grime, new Vector3(R(0.1f, 0.7f), 0.0021f, R(0.9f, 1.5f)), OnFloor * Quaternion.Euler(0, 0, 70f), new Vector2(1.5f, 1.0f), GrimeKit.Puddle);
            Drip(root, new Vector3(-2.1f, 2.58f, 0.85f));

            // Ślady palców przy drzwiach – ktoś próbował wyjść (od komory 03, gdzie „07” nie zdążył)
            if (lab >= 3)
            {
                GrimeKit.Place("Smear_Door", grime, new Vector3(0.84f, 1.12f, d - gap - 0.002f), Quaternion.Euler(0, 0, 14f), new Vector2(0.24f, 0.42f), GrimeKit.Smear);
                if (lab >= 5) GrimeKit.Place("Smear_Wall", grime, new Vector3(-1.0f, 0.85f, d - gap - 0.002f), Quaternion.Euler(0, 0, -22f), new Vector2(0.26f, 0.5f), GrimeKit.Smear);
            }
        }

        private static void Drip(Transform root, Vector3 from)
        {
            var go = new GameObject("Drip");
            go.transform.SetParent(root, false);
            go.transform.localPosition = from;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = Mathf.Sqrt(2f * from.y / 9.81f); // znika dokładnie przy podłodze
            main.startSpeed = 0f;
            main.startSize = 0.014f;
            main.gravityModifier = 1f;
            main.maxParticles = 8;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0.8f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.01f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GrimeKit.Particle("M_Drip", new Color(0.7f, 0.8f, 0.85f, 0.6f));
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0.012f;
        }

        private static void Dust(Transform root)
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, 1.5f, 0);
            PropModels.Particles(go, GrimeKit.Particle("M_Dust", new Color(0.8f, 0.85f, 0.8f, 0.16f)), 14f, 14f, new Vector2(0.004f, 0.011f), 200,
                shape => { shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(4.6f, 2.4f, 5.6f); },
                new Vector3(0.004f, -0.012f, 0.006f), 0.06f);
        }
    }
}
