using System.Text.RegularExpressions;
using QuantumRoom.Atmosphere;
using TMPro;
using UnityEngine;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Rekwizyty komory z prymitywów: szafa serwerowa z diodami, regał, butle z gazem, dewar, krzesło,
    /// kartki, kable, gaśnica, tabliczka ostrzegawcza, numer komory, zatrzymany zegar i napis na ścianie.
    /// Układ jest losowany z ziarnem = numer komory (powtarzalny), a bałagan rośnie z każdą komorą.
    ///
    /// Układ pokoju: podłoga y = 0, ściany wewnętrzne x = ±2,5 i z = ±3; komputer pod ścianą południową,
    /// drzwi pośrodku ściany północnej, gracz startuje przy (1,6; 1,6) patrząc na ścianę wschodnią.
    /// </summary>
    internal static class LabPropsBuilder
    {
        private static readonly Color ScrawlColor = new Color(0.38f, 0.05f, 0.03f, 0.92f);
        private static readonly Color StencilColor = new Color(0.32f, 0.33f, 0.31f, 0.9f);

        private sealed class PropMaterials
        {
            public readonly Material Paper = Materials.Get("M_Paper", new Color(0.82f, 0.8f, 0.74f), 0.15f);
            public readonly Material Cardboard = Materials.Get("M_Cardboard", new Color(0.5f, 0.38f, 0.25f), 0.1f);
            public readonly Material PaintBlue = Materials.Get("M_PaintBlue", new Color(0.18f, 0.28f, 0.42f), 0.55f, metallic: 0.3f);
            public readonly Material PaintGreen = Materials.Get("M_PaintGreen", new Color(0.16f, 0.36f, 0.22f), 0.55f, metallic: 0.3f);
            public readonly Material PaintRed = Materials.Get("M_PaintRed", new Color(0.62f, 0.06f, 0.04f), 0.6f, metallic: 0.2f);
            public readonly Material SignYellow = Materials.Get("M_SignYellow", new Color(0.85f, 0.68f, 0.08f), 0.4f);
            public readonly Material GlassAmber = Materials.Get("M_GlassAmber", new Color(0.45f, 0.22f, 0.05f), 0.92f);
            public readonly Material GlassClear = Materials.Get("M_GlassClear", new Color(0.55f, 0.65f, 0.65f), 0.95f);
            public readonly Material Rubber = Materials.Get("M_Rubber", new Color(0.04f, 0.04f, 0.04f), 0.25f);
            public readonly Material ClockFace = Materials.Get("M_ClockFace", new Color(0.85f, 0.84f, 0.8f), 0.3f);
            // Diody: emisja włączona, kolor ustawia BlinkingLights.
            public readonly Material Led = Materials.Get("M_Led", Color.black, 0.8f, emission: Color.black);
        }

        internal static void Build(Materials m, LabConfig config, TMP_FontAsset stencilFont)
        {
            int lab = LabNumber(config);
            var rng = new System.Random(1000 + lab);
            var p = new PropMaterials();
            var root = new GameObject("Props").transform;

            BuildServerRack(root, m, p);
            BuildCables(root, p, rng);
            BuildShelf(root, m, p, rng);
            BuildGasCylinders(root, m, p);
            BuildDewar(root, m);
            BuildExtinguisher(root, p);
            BuildChair(root, m, p, lab, rng, config.TileStation);
            BuildPapers(root, p, lab, rng, onDesk: config.HasDesk);
            BuildReadableNote(root, lab, config.NoteText);
            ScientistBodyBuilder.Build(root, m, config.Body);
            BuildWarningSign(root, p, stencilFont);
            BuildClock(root, p);

            WorldText("RoomNumber", root, new Vector3(-1.45f, 2.3f, 2.985f), Quaternion.identity, new Vector2(1.5f, 0.32f),
                $"KOMORA {lab:00}", StencilColor, stencilFont, FontStyles.Bold);

            if (!string.IsNullOrEmpty(config.WallMessage))
            {
                // Na ścianie wschodniej, w polu widzenia gracza tuż po przebudzeniu.
                WorldText("WallScrawl", root, new Vector3(2.49f, 1.55f, 2.0f), Quaternion.Euler(0, 90f, -5f), new Vector2(1.6f, 0.7f),
                    config.WallMessage, ScrawlColor, null, FontStyles.Bold | FontStyles.Italic);
            }
        }

        private static int LabNumber(LabConfig config)
        {
            var match = Regex.Match(config.Name ?? string.Empty, @"\d+");
            return match.Success ? int.Parse(match.Value) : 1;
        }

        // ───────────────────────────── Szafa serwerowa ─────────────────────────────

        private static void BuildServerRack(Transform root, Materials m, PropMaterials p)
        {
            var rack = new GameObject("ServerRack").transform;
            rack.SetParent(root, false);

            // Front szafy w x = −1,7 (skierowany do pokoju), tył przy ścianie zachodniej.
            Box("Rack_Body", rack, new Vector3(-2.1f, 1.0f, -2.35f), new Vector3(0.8f, 2.0f, 0.6f), m.Metal, 1.2f);

            var leds = new System.Collections.Generic.List<Renderer>();
            for (int unit = 0; unit < 7; unit++)
            {
                float y = 0.35f + unit * 0.22f;
                Box($"Rack_Unit{unit}", rack, new Vector3(-1.69f, y, -2.35f), new Vector3(0.02f, 0.17f, 0.5f), m.Plastic, 0.6f);
                for (int led = 0; led < 5; led++)
                {
                    var l = Box($"Rack_Led{unit}_{led}", rack, new Vector3(-1.677f, y + 0.05f, -2.55f + led * 0.035f),
                        new Vector3(0.008f, 0.012f, 0.014f), p.Led);
                    RemoveCollider(l);
                    leds.Add(l.GetComponent<Renderer>());
                }
            }

            var blinking = rack.gameObject.AddComponent<BlinkingLights>();
            SetRefArray(blinking, "leds", leds.ToArray());

            // Słabe zielone światło od diod na podłodze i ścianie.
            var glow = new GameObject("Rack_Glow").AddComponent<Light>();
            glow.transform.SetParent(rack, false);
            glow.transform.localPosition = new Vector3(-1.5f, 1.1f, -2.35f);
            glow.type = LightType.Point;
            glow.color = new Color(0.3f, 1f, 0.45f);
            glow.intensity = 0.25f;
            glow.range = 1.6f;
        }

        // ───────────────────────────── Kable ─────────────────────────────

        private static void BuildCables(Transform root, PropMaterials p, System.Random rng)
        {
            var cables = new GameObject("Cables").transform;
            cables.SetParent(root, false);

            // Od biurka do szafy serwerowej (z załamaniem) i od biurka do kriostatu.
            Cable(cables, p, new Vector3(-0.8f, 0, -2.55f), new Vector3(-1.25f, 0, -2.2f));
            Cable(cables, p, new Vector3(-1.25f, 0, -2.2f), new Vector3(-1.7f, 0, -2.25f));
            Cable(cables, p, new Vector3(-0.75f, 0, -2.65f), new Vector3(-1.7f, 0, -2.45f));
            Cable(cables, p, new Vector3(0.85f, 0, -2.45f), new Vector3(1.28f, 0, -2.4f));
            Cable(cables, p, new Vector3(0.8f, 0, -2.6f), new Vector3(1.25f, 0, -2.75f + (float)rng.NextDouble() * 0.1f));
        }

        private static void Cable(Transform parent, PropMaterials p, Vector3 from, Vector3 to)
        {
            const float diameter = 0.022f;
            Vector3 d = to - from;
            var c = Cylinder("Cable", parent, (from + to) / 2f + Vector3.up * diameter / 2f, diameter, d.magnitude, p.Rubber);
            c.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            RemoveCollider(c);
        }

        // ───────────────────────────── Regał ─────────────────────────────

        private static void BuildShelf(Transform root, Materials m, PropMaterials p, System.Random rng)
        {
            var shelf = new GameObject("Shelf").transform;
            shelf.SetParent(root, false);

            const float x0 = -2.48f, x1 = -2.12f, z0 = -0.98f, z1 = 0.38f, height = 1.9f;
            foreach (float x in new[] { x0, x1 })
                foreach (float z in new[] { z0, z1 })
                    Box("Shelf_Post", shelf, new Vector3(x, height / 2f, z), new Vector3(0.03f, height, 0.03f), m.Metal);

            Material[] binderColors = { p.PaintBlue, p.PaintGreen, p.PaintRed, m.Plastic, p.Cardboard };
            float[] levels = { 0.05f, 0.5f, 0.95f, 1.4f, 1.85f };
            foreach (float y in levels)
            {
                Box("Shelf_Board", shelf, new Vector3(-2.3f, y, (z0 + z1) / 2f), new Vector3(0.4f, 0.02f, z1 - z0 + 0.04f), m.Metal, 1.2f);
                if (y > 1.8f) continue; // na górnej półce nic – nie widać

                float z = z0 + 0.08f;
                while (z < z1 - 0.12f)
                {
                    double roll = rng.NextDouble();
                    float top = y + 0.01f;
                    if (roll < 0.4)
                    {
                        // Segregator stojący
                        float w = 0.05f + (float)rng.NextDouble() * 0.03f;
                        Box("Binder", shelf, new Vector3(-2.3f, top + 0.15f, z + w / 2f), new Vector3(0.26f, 0.3f, w),
                            binderColors[rng.Next(binderColors.Length)]);
                        z += w + 0.005f;
                    }
                    else if (roll < 0.7)
                    {
                        // Butelka z odczynnikiem
                        float d = 0.07f + (float)rng.NextDouble() * 0.04f;
                        float h = 0.18f + (float)rng.NextDouble() * 0.1f;
                        var bottle = Cylinder("Bottle", shelf, new Vector3(-2.3f + (float)(rng.NextDouble() - 0.5) * 0.15f, top + h / 2f, z + d / 2f),
                            d, h, rng.NextDouble() < 0.6 ? p.GlassAmber : p.GlassClear);
                        RemoveCollider(bottle);
                        var cap = Cylinder("Bottle_Cap", shelf, bottle.transform.localPosition + Vector3.up * (h / 2f + 0.015f), d * 0.45f, 0.03f, p.Rubber);
                        RemoveCollider(cap);
                        z += d + 0.03f;
                    }
                    else if (roll < 0.85)
                    {
                        // Karton
                        float w = 0.22f + (float)rng.NextDouble() * 0.1f;
                        float h = Mathf.Min(0.38f, 0.15f + (float)rng.NextDouble() * 0.2f);
                        var box = Box("CardboardBox", shelf, new Vector3(-2.28f, top + h / 2f, z + w / 2f), new Vector3(0.3f, h, w), p.Cardboard);
                        box.transform.localRotation = Quaternion.Euler(0, (float)(rng.NextDouble() - 0.5) * 12f, 0);
                        z += w + 0.03f;
                    }
                    else
                    {
                        z += 0.08f + (float)rng.NextDouble() * 0.1f; // luka
                    }
                }
            }
        }

        // ───────────────────────────── Butle i dewar ─────────────────────────────

        private static void BuildGasCylinders(Transform root, Materials m, PropMaterials p)
        {
            var gas = new GameObject("GasCylinders").transform;
            gas.SetParent(root, false);

            (float z, Material paint)[] cylinders = { (-1.72f, p.PaintBlue), (-1.38f, p.PaintGreen) };
            foreach (var (z, paint) in cylinders)
            {
                Cylinder("Gas_Body", gas, new Vector3(2.33f, 0.72f, z), 0.23f, 1.44f, paint);
                Cylinder("Gas_Shoulder", gas, new Vector3(2.33f, 1.47f, z), 0.16f, 0.08f, paint);
                Cylinder("Gas_Valve", gas, new Vector3(2.33f, 1.56f, z), 0.06f, 0.12f, m.Steel);
                var handle = Box("Gas_ValveHandle", gas, new Vector3(2.33f, 1.6f, z), new Vector3(0.1f, 0.015f, 0.015f), p.Rubber);
                RemoveCollider(handle);
            }

            // Pas mocujący do ściany
            Box("Gas_Strap", gas, new Vector3(2.47f, 1.1f, -1.55f), new Vector3(0.03f, 0.05f, 0.75f), m.Metal);
            Box("Gas_Strap2", gas, new Vector3(2.47f, 0.5f, -1.55f), new Vector3(0.03f, 0.05f, 0.75f), m.Metal);
        }

        private static void BuildDewar(Transform root, Materials m)
        {
            var dewar = new GameObject("Dewar").transform;
            dewar.SetParent(root, false);
            Cylinder("Dewar_Body", dewar, new Vector3(2.12f, 0.32f, -2.72f), 0.35f, 0.64f, m.Steel);
            Cylinder("Dewar_Neck", dewar, new Vector3(2.12f, 0.67f, -2.72f), 0.14f, 0.08f, m.Steel);
            Cylinder("Dewar_Lid", dewar, new Vector3(2.12f, 0.72f, -2.72f), 0.17f, 0.03f, m.Plastic);
        }

        // ───────────────────────────── Gaśnica ─────────────────────────────

        private static void BuildExtinguisher(Transform root, PropMaterials p)
        {
            var ext = new GameObject("Extinguisher").transform;
            ext.SetParent(root, false);
            Cylinder("Ext_Body", ext, new Vector3(1.15f, 0.27f, 2.86f), 0.16f, 0.5f, p.PaintRed);
            Cylinder("Ext_Top", ext, new Vector3(1.15f, 0.55f, 2.86f), 0.07f, 0.06f, p.Rubber);
            var hose = Box("Ext_Hose", ext, new Vector3(1.22f, 0.42f, 2.86f), new Vector3(0.02f, 0.25f, 0.02f), p.Rubber);
            hose.transform.localRotation = Quaternion.Euler(0, 0, 12f);
            RemoveCollider(hose);
        }

        // ───────────────────────────── Krzesło ─────────────────────────────

        /// <summary>Krzesło biurowe: w komorach 1–2 stoi przy biurku, od komory 3 leży przewrócone.</summary>
        private static void BuildChair(Transform root, Materials m, PropMaterials p, int lab, System.Random rng, bool stationRoom)
        {
            var chair = new GameObject("Chair").transform;
            chair.SetParent(root, false);

            Box("Chair_Seat", chair, new Vector3(0, 0.48f, 0), new Vector3(0.46f, 0.06f, 0.46f), m.Plastic, 0.6f);
            Box("Chair_Back", chair, new Vector3(0, 0.8f, -0.21f), new Vector3(0.44f, 0.5f, 0.05f), m.Plastic, 0.6f);
            Cylinder("Chair_Pole", chair, new Vector3(0, 0.26f, 0), 0.05f, 0.42f, m.Steel);
            for (int i = 0; i < 5; i++)
            {
                var leg = Box("Chair_Leg", chair, Vector3.zero, new Vector3(0.3f, 0.03f, 0.04f), m.Metal);
                leg.transform.localRotation = Quaternion.Euler(0, i * 72f, 0);
                leg.transform.localPosition = leg.transform.localRotation * new Vector3(0.15f, 0.04f, 0);
                var wheel = Cylinder("Chair_Wheel", chair, leg.transform.localRotation * new Vector3(0.29f, 0.025f, 0), 0.05f, 0.03f, p.Rubber);
                wheel.transform.localRotation = Quaternion.Euler(90f, i * 72f, 0);
                RemoveCollider(wheel);
            }

            float yaw = (float)rng.NextDouble() * 360f;
            if (stationRoom)
            {
                // Przed konsolą stanowiska jest pusto – krzesło stoi z boku pokoju.
                chair.localPosition = lab <= 2 ? new Vector3(1.5f, 0, 0.3f) : new Vector3(1.5f, 0.3f, 0.3f);
                chair.localRotation = lab <= 2 ? Quaternion.Euler(0, yaw, 0) : Quaternion.Euler(0, yaw, 90f);
            }
            else if (lab <= 2)
            {
                chair.localPosition = new Vector3(0.55f, 0, -1.6f);
                chair.localRotation = Quaternion.Euler(0, 160f + (float)(rng.NextDouble() - 0.5) * 50f, 0);
            }
            else
            {
                // Przewrócone na bok, w losowym miejscu przed biurkiem.
                chair.localPosition = new Vector3(-0.7f + (float)rng.NextDouble() * 0.6f, 0.3f, -1.1f + (float)rng.NextDouble() * 0.5f);
                chair.localRotation = Quaternion.Euler(0, yaw, 90f);
            }
        }

        // ───────────────────────────── Kartki ─────────────────────────────

        /// <summary>Rozrzucone kartki – im dalsza komora, tym więcej.</summary>
        private static void BuildPapers(Transform root, PropMaterials p, int lab, System.Random rng, bool onDesk)
        {
            var papers = new GameObject("Papers").transform;
            papers.SetParent(root, false);

            int count = 3 + lab * 2;
            for (int i = 0; i < count; i++)
            {
                float x = -2.1f + (float)rng.NextDouble() * 4.2f;
                float z = -2.0f + (float)rng.NextDouble() * 4.4f;
                var sheet = Box("Paper", papers, new Vector3(x, 0.001f + i * 0.0004f, z), new Vector3(0.21f, 0.0015f, 0.297f), p.Paper);
                sheet.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                RemoveCollider(sheet);
            }

            // Kilka kartek na biurku obok klawiatury (tylko w komorach z komputerem)
            for (int i = 0; i < (onDesk ? 3 : 0); i++)
            {
                var sheet = Box("Paper_Desk", papers, new Vector3(0.45f + i * 0.02f, 0.767f + i * 0.0015f, -2.3f + i * 0.03f),
                    new Vector3(0.21f, 0.0015f, 0.297f), p.Paper);
                sheet.transform.localRotation = Quaternion.Euler(0, -15f + i * 9f, 0);
                RemoveCollider(sheet);
            }
        }

        // ───────────────────────────── Notatka fabularna ─────────────────────────────

        /// <summary>
        /// Miejsca notatek (x, z) – w otwartej części pokoju, z dala od krzesła, regału i szafy.
        /// W każdej komorze gdzie indziej, żeby gracz musiał się rozejrzeć.
        /// </summary>
        private static readonly Vector2[] NoteSpots =
        {
            new Vector2(0.9f, 0.5f),   // 01 – blisko miejsca przebudzenia
            new Vector2(-1.1f, 1.7f),
            new Vector2(1.2f, -0.9f),
            new Vector2(-1.3f, 1.2f),
            new Vector2(0.9f, 1.9f),
            new Vector2(1.3f, -1.0f),
            new Vector2(-1.2f, 1.9f),
        };

        /// <summary>Pulsująca kartka z fragmentem historii (<see cref="ReadableNote"/>).</summary>
        private static void BuildReadableNote(Transform root, int lab, string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            var spot = NoteSpots[Mathf.Clamp(lab - 1, 0, NoteSpots.Length - 1)];
            var material = Materials.Get("M_NotePaper", new Color(0.93f, 0.88f, 0.72f), 0.2f,
                emission: new Color(1f, 0.85f, 0.55f) * 0.2f);

            // Nieco grubsza i wyżej niż zwykłe kartki (bez migotania nakładających się powierzchni);
            // collider zostaje – w niego trafia promień interakcji.
            var note = Box("StoryNote", root, new Vector3(spot.x, 0.004f, spot.y), new Vector3(0.22f, 0.004f, 0.3f), material);
            note.transform.localRotation = Quaternion.Euler(0, 25f + lab * 47f, 0);
            AddReachZone(note, new Vector3(0.6f, 0.9f, 0.7f));

            // Świecąca obwódka: nieco większa płytka pod kartką – widać ją jako jasną ramkę (bloom) wokół kartki.
            var glowMaterial = Materials.Get("M_NoteGlow", new Color(0.3f, 0.22f, 0.1f), 0.3f,
                emission: new Color(1f, 0.8f, 0.45f) * 2f);
            var outline = Box("StoryNote_Outline", root, new Vector3(spot.x, 0.0022f, spot.y), new Vector3(0.27f, 0.002f, 0.35f), glowMaterial);
            outline.transform.localRotation = note.transform.localRotation;
            RemoveCollider(outline);

            // Delikatna łuna na podłodze wokół kartki
            var lightGo = new GameObject("StoryNote_Glow");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(spot.x, 0.25f, spot.y);
            var glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.8f, 0.5f);
            glow.intensity = 0.9f;
            glow.range = 1f;
            glow.shadows = LightShadows.None;

            var readable = note.AddComponent<Gameplay.ReadableNote>();
            var so = new UnityEditor.SerializedObject(readable);
            so.FindProperty("text").stringValue = text;
            so.FindProperty("noteRenderer").objectReferenceValue = note.GetComponent<Renderer>();
            so.FindProperty("outlineRenderer").objectReferenceValue = outline.GetComponent<Renderer>();
            so.FindProperty("outlineLight").objectReferenceValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Niewidzialna, wyższa strefa interakcji (wyzwalacz) nad płaskim obiektem na podłodze:
        /// wystarczy spojrzeć w okolice kartki z wysokości wzroku – bez kucania i celowania w 4 mm.
        /// Wyzwalacz nie blokuje chodzenia. <paramref name="worldSize"/> w metrach, od podłogi w górę.
        /// </summary>
        internal static void AddReachZone(GameObject target, Vector3 worldSize)
        {
            var zone = target.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            Vector3 s = target.transform.lossyScale;
            zone.size = new Vector3(worldSize.x / s.x, worldSize.y / s.y, worldSize.z / s.z);
            // Dolna krawędź na wysokości podłogi (obiekt leży tuż nad nią).
            zone.center = new Vector3(0f, (worldSize.y / 2f - target.transform.position.y) / s.y, 0f);
        }

        // ───────────────────────────── Tabliczka i zegar ─────────────────────────────

        private static void BuildWarningSign(Transform root, PropMaterials p, TMP_FontAsset font)
        {
            var sign = new GameObject("WarningSign").transform;
            sign.SetParent(root, false);
            var plate = Box("Sign_Plate", sign, new Vector3(2.492f, 1.6f, -2.05f), new Vector3(0.012f, 0.3f, 0.42f), p.SignYellow);
            RemoveCollider(plate);
            WorldText("Sign_Text", sign, new Vector3(2.484f, 1.6f, -2.05f), Quaternion.Euler(0, 90f, 0), new Vector2(0.38f, 0.26f),
                "UWAGA\nKRIOGENIKA\n0,01 K", Color.black, font, FontStyles.Bold);
        }

        /// <summary>Zegar zatrzymany o 03:12 – ta sama godzina co w logach sesji.</summary>
        private static void BuildClock(Transform root, PropMaterials p)
        {
            var clock = new GameObject("Clock").transform;
            clock.SetParent(root, false);
            clock.localPosition = new Vector3(1.45f, 2.3f, 2.98f);

            var rim = Cylinder("Clock_Rim", clock, new Vector3(0, 0, 0.005f), 0.33f, 0.03f, p.Rubber);
            rim.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            RemoveCollider(rim);
            var face = Cylinder("Clock_Face", clock, new Vector3(0, 0, -0.006f), 0.3f, 0.012f, p.ClockFace);
            face.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            RemoveCollider(face);

            // Patrząc w +z dodatni kąt wokół osi z obraca przeciwnie do wskazówek – stąd −kąt w ClockHand.
            ClockHand(clock, p, "Clock_Hour", 96f, 0.075f, 0.014f);   // 3 h 12 min → 96°
            ClockHand(clock, p, "Clock_Minute", 72f, 0.12f, 0.009f);  // 12 min → 72°
        }

        private static void ClockHand(Transform clock, PropMaterials p, string name, float angle, float length, float width)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(clock, false);
            pivot.localPosition = new Vector3(0, 0, -0.016f);
            pivot.localRotation = Quaternion.Euler(0, 0, -angle);
            var hand = Box(name + "_Mesh", pivot, new Vector3(0, length / 2f, 0), new Vector3(width, length, 0.004f), p.Rubber);
            RemoveCollider(hand);
        }

        // ───────────────────────────── Pomocnicze ─────────────────────────────

        internal static TextMeshPro WorldText(string name, Transform parent, Vector3 position, Quaternion rotation, Vector2 size,
            string text, Color color, TMP_FontAsset font, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;

            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true; // tekst dopasowuje się do prostokąta podanego w metrach
            tmp.fontSizeMin = 0.05f;
            tmp.fontSizeMax = 30f;
            tmp.rectTransform.sizeDelta = size;
            return tmp;
        }

        private static void RemoveCollider(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
        }
    }
}
