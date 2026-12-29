using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static QuantumRoom.EditorTools.Lab01SceneBuilder;

namespace QuantumRoom.EditorTools
{
    internal enum BodyOutfit
    {
        /// <summary>Biały fartuch, koszula z krawatem, ciemne spodnie – naukowiec.</summary>
        LabCoat,
        /// <summary>Granatowy kombinezon roboczy z odblaskami, pas z narzędziami, buty robocze – technik / operator.</summary>
        TechOveralls,
        /// <summary>Szary kombinezon uczestnika z numerem na piersi i plecach, opaska na nadgarstku, bose stopy.</summary>
        ParticipantJumpsuit,
    }

    internal enum BodyPose
    {
        /// <summary>Siedzi pod ścianą, głowa opadła na pierś, jedna ręka na podłodze, noga zgięta.</summary>
        SittingSlumped,
        /// <summary>Siedzi pod ścianą, głowa odchylona na ścianę, ręce na kolanach, nogi rozłożone.</summary>
        SittingHeadBack,
        /// <summary>Leży twarzą do ziemi, prawa ręka wyciągnięta przed siebie (w stronę drzwi).</summary>
        LyingReaching,
    }

    internal enum HairStyle { Short, Bald, Bun }

    internal enum GlassesMode { None, OnFace, OnFloor }

    /// <summary>Wygląd i ułożenie ciała w komorze (wpis w <see cref="LabConfig.Body"/>).</summary>
    internal sealed class BodySpec
    {
        public BodyOutfit Outfit = BodyOutfit.LabCoat;
        public BodyPose Pose = BodyPose.SittingSlumped;
        public HairStyle Hair = HairStyle.Short;
        public Color HairColor = new Color(0.3f, 0.28f, 0.26f);
        public Color SkinColor = new Color(0.66f, 0.6f, 0.56f);
        public GlassesMode Glasses = GlassesMode.None;
        public bool Clipboard;
        /// <summary>Latarka na podłodze, wciąż świecąca (światło punktowe wzdłuż podłogi).</summary>
        public bool Flashlight;
        /// <summary>Napis na identyfikatorze / naszywce / numer uczestnika.</summary>
        public string Badge;
        /// <summary>Tekst po obejrzeniu [E]; null = ciała nie da się obejrzeć.</summary>
        public string InspectText;
        /// <summary>Pozycja w pokoju; dla póz siedzących – punkt przy ścianie (plecy).</summary>
        public Vector3 Position;
        /// <summary>Obrót wokół osi Y: lokalne +z (przód postaci / kierunek głowy w pozie leżącej) → świat.</summary>
        public float Yaw;
    }

    /// <summary>
    /// Ciało z prymitywów oparte na „szkielecie” punktów (miednica, klatka, barki, łokcie, nadgarstki, biodra,
    /// kolana, kostki). Poza = zestaw punktów, strój = kolory i dodatki. Bez krwi – niepokój budzi sama obecność.
    /// </summary>
    internal static class ScientistBodyBuilder
    {
        private sealed class Skeleton
        {
            public Vector3 Pelvis, Chest; // Chest = podstawa szyi
            public Vector3 Right = Vector3.right; // prawa strona postaci (do ustalenia przodu tułowia)
            public Quaternion Head;
            public Vector3 HeadCenter;
            public Vector3 ShoulderR, ShoulderL, ElbowR, ElbowL, WristR, WristL;
            public Vector3 HipR, HipL, KneeR, KneeL, AnkleR, AnkleL;
            public Vector3 ToeR, ToeL; // kierunek palców stopy
            public bool Lying;
        }

        private sealed class Palette
        {
            public Material Torso, Sleeves, Legs, Feet, FeetSole, Skin, SkinDark, Hair, Accent, Detail, Reflective, Shirt, Tie, Paper;
        }

        internal static void Build(Transform root, Materials m, BodySpec spec)
        {
            if (spec == null) return;

            var body = new GameObject($"Body_{spec.Outfit}").transform;
            body.SetParent(root, false);
            body.localPosition = spec.Position;
            body.localRotation = Quaternion.Euler(0, spec.Yaw, 0);

            var s = GetSkeleton(spec.Pose);
            var c = GetPalette(spec, m);

            BuildTorso(body, s, c, spec);
            BuildHead(body, s, c, spec);
            BuildArms(body, s, c, spec);
            BuildLegs(body, s, c, spec);
            MergeParts(body, c, spec);
            BuildFloorProps(body, s, c, spec, m);
            AddColliderAndInspect(body, s, spec);
            AddSpotlight(body, s);
        }

        /// <summary>Kapsuły i kule jednego materiału → jedna gładka siatka (ubranie z fałdami, twarz i dłonie bez łączeń).</summary>
        private static void MergeParts(Transform body, Palette c, BodySpec spec)
        {
            var cloth = new BodyMesher.Options { Voxel = 0.012f, Blend = 0.06f, Wrinkle = 0.0035f };
            BodyMesher.Merge(body, c.Torso, "Clothes", cloth);
            if (c.Legs != c.Torso) BodyMesher.Merge(body, c.Legs, "Trousers_Merged", cloth);
            BodyMesher.Merge(body, c.Skin, "Skin_Merged", new BodyMesher.Options { Voxel = 0.006f, Blend = 0.018f });
            BodyMesher.Merge(body, c.Hair, "Hair_Merged", new BodyMesher.Options { Voxel = 0.007f, Blend = 0.02f, Wrinkle = 0.004f, WrinkleFrequency = 45f });
            if (c.Feet != c.Skin) BodyMesher.Merge(body, c.Feet, "Footwear", new BodyMesher.Options { Voxel = 0.008f, Blend = 0.03f, Wrinkle = 0.002f });
        }

        /// <summary>
        /// Zimne światło punktowe z sufitu nad ciałem, lekko migoczące (jak uszkodzona lampa awaryjna) –
        /// ciało jest dobrze widoczne nawet w ciemnej komorze i przyciąga wzrok.
        /// </summary>
        private static void AddSpotlight(Transform body, Skeleton s)
        {
            Vector3 center = (s.Pelvis + s.Chest) * 0.5f;
            center = Vector3.Lerp(center, (s.KneeR + s.KneeL) * 0.5f, 0.3f);

            var go = new GameObject("Body_Spotlight");
            go.transform.SetParent(body, false);
            go.transform.localPosition = new Vector3(center.x, Height - 0.12f, center.z);
            go.transform.localRotation = Quaternion.Euler(90f, 0, 0); // w dół

            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(0.78f, 0.88f, 1f);
            light.intensity = 2.6f;
            light.range = Height + 0.6f;
            light.spotAngle = 62f;
            light.innerSpotAngle = 28f;
            light.shadows = LightShadows.Soft;

            var flicker = go.AddComponent<Atmosphere.LightFlicker>();
            var so = new UnityEditor.SerializedObject(flicker);
            so.FindProperty("targetLight").objectReferenceValue = light;
            so.FindProperty("noiseAmount").floatValue = 0.12f;
            so.FindProperty("noiseSpeed").floatValue = 5f;
            so.FindProperty("burstInterval").vector2Value = new Vector2(10f, 25f);
            so.FindProperty("burstFlickers").vector2IntValue = new Vector2Int(1, 3);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Mała oprawa lampy na suficie
            var lampMat = Materials.Get("M_BodyLamp", new Color(0.2f, 0.2f, 0.22f), 0.6f, emission: new Color(0.78f, 0.88f, 1f) * 1.5f);
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lamp.name = "Body_Lamp";
            lamp.transform.SetParent(body, false);
            lamp.transform.localPosition = new Vector3(center.x, Height - 0.03f, center.z);
            lamp.transform.localScale = new Vector3(0.22f, 0.02f, 0.22f);
            lamp.GetComponent<Renderer>().sharedMaterial = lampMat;
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
        }

        // ───────────────────────────── Pozy ─────────────────────────────

        /// <summary>Układ lokalny: plecy przy ścianie w z = 0 (pozy siedzące), twarz w +z, x = prawa strona, y = góra.</summary>
        private static Skeleton GetSkeleton(BodyPose pose)
        {
            switch (pose)
            {
                case BodyPose.SittingHeadBack:
                    return new Skeleton
                    {
                        Pelvis = new Vector3(0, 0.14f, 0.2f), Chest = new Vector3(0, 0.74f, 0.07f),
                        HeadCenter = new Vector3(0.01f, 0.9f, 0.05f), Head = Quaternion.Euler(-28f, 10f, 6f),
                        ShoulderR = new Vector3(0.21f, 0.69f, 0.1f), ShoulderL = new Vector3(-0.21f, 0.69f, 0.1f),
                        ElbowR = new Vector3(0.27f, 0.42f, 0.2f), ElbowL = new Vector3(-0.27f, 0.42f, 0.2f),
                        WristR = new Vector3(0.12f, 0.25f, 0.44f), WristL = new Vector3(-0.1f, 0.25f, 0.46f),
                        HipR = new Vector3(0.1f, 0.1f, 0.2f), HipL = new Vector3(-0.1f, 0.1f, 0.2f),
                        KneeR = new Vector3(0.17f, 0.11f, 0.6f), KneeL = new Vector3(-0.17f, 0.11f, 0.6f),
                        AnkleR = new Vector3(0.25f, 0.07f, 0.97f), AnkleL = new Vector3(-0.25f, 0.07f, 0.97f),
                        ToeR = new Vector3(0.4f, 0.9f, 0.15f), ToeL = new Vector3(-0.4f, 0.9f, 0.15f),
                    };

                case BodyPose.LyingReaching:
                    // Leży wzdłuż +z (głowa w +z), twarzą w dół, głowa obrócona policzkiem do podłogi.
                    return new Skeleton
                    {
                        Lying = true,
                        Pelvis = new Vector3(0, 0.12f, 0.9f), Chest = new Vector3(0, 0.13f, 1.45f),
                        HeadCenter = new Vector3(0.02f, 0.1f, 1.6f),
                        Head = Quaternion.LookRotation(new Vector3(-1f, -0.25f, 0.1f), new Vector3(0, 0.1f, 1f)),
                        ShoulderR = new Vector3(0.2f, 0.12f, 1.4f), ShoulderL = new Vector3(-0.2f, 0.12f, 1.4f),
                        ElbowR = new Vector3(0.28f, 0.06f, 1.68f), ElbowL = new Vector3(-0.33f, 0.06f, 1.2f),
                        WristR = new Vector3(0.32f, 0.04f, 1.95f), WristL = new Vector3(-0.28f, 0.04f, 0.95f),
                        HipR = new Vector3(0.1f, 0.11f, 0.85f), HipL = new Vector3(-0.1f, 0.11f, 0.85f),
                        KneeR = new Vector3(0.14f, 0.08f, 0.45f), KneeL = new Vector3(-0.22f, 0.08f, 0.48f),
                        AnkleR = new Vector3(0.16f, 0.06f, 0.06f), AnkleL = new Vector3(-0.3f, 0.06f, 0.12f),
                        ToeR = new Vector3(0.1f, -0.35f, -0.93f), ToeL = new Vector3(-0.2f, -0.35f, -0.92f),
                    };

                default: // SittingSlumped
                    return new Skeleton
                    {
                        Pelvis = new Vector3(0, 0.14f, 0.2f), Chest = new Vector3(0, 0.74f, 0.07f),
                        HeadCenter = new Vector3(0.05f, 0.87f, 0.13f), Head = Quaternion.Euler(25f, 0, -18f),
                        ShoulderR = new Vector3(0.21f, 0.69f, 0.1f), ShoulderL = new Vector3(-0.21f, 0.69f, 0.1f),
                        ElbowR = new Vector3(0.26f, 0.42f, 0.18f), ElbowL = new Vector3(-0.3f, 0.42f, 0.12f),
                        WristR = new Vector3(0.18f, 0.22f, 0.42f), WristL = new Vector3(-0.36f, 0.06f, 0.3f),
                        HipR = new Vector3(0.1f, 0.1f, 0.2f), HipL = new Vector3(-0.1f, 0.1f, 0.2f),
                        KneeR = new Vector3(0.13f, 0.11f, 0.6f), KneeL = new Vector3(-0.14f, 0.38f, 0.5f),
                        AnkleR = new Vector3(0.16f, 0.07f, 0.98f), AnkleL = new Vector3(-0.15f, 0.08f, 0.72f),
                        ToeR = new Vector3(0.15f, 0.95f, 0.15f), ToeL = new Vector3(0, 0, 1f),
                    };
            }
        }

        // ───────────────────────────── Stroje ─────────────────────────────

        private static Material Mat(string kind, Color color, float smoothness, Color? emission = null) =>
            Materials.Get($"M_Body_{kind}_{ColorUtility.ToHtmlStringRGB(color)}", color, smoothness, emission: emission);

        private static Palette GetPalette(BodySpec spec, Materials m)
        {
            var skin = spec.SkinColor;
            var c = new Palette
            {
                Skin = Mat("Skin", skin, 0.3f),
                SkinDark = Mat("SkinDark", skin * 0.7f, 0.25f),
                Hair = Mat("Hair", spec.HairColor, 0.15f),
                Detail = Mat("Detail", new Color(0.05f, 0.05f, 0.06f), 0.5f),
                Paper = Mat("Paper", new Color(0.85f, 0.84f, 0.8f), 0.15f),
            };

            switch (spec.Outfit)
            {
                case BodyOutfit.TechOveralls:
                    c.Torso = c.Sleeves = c.Legs = Mat("Overalls", new Color(0.17f, 0.26f, 0.45f), 0.2f);
                    c.Accent = Mat("ToolBelt", new Color(0.22f, 0.14f, 0.08f), 0.35f);
                    c.Reflective = Mat("Reflective", new Color(0.75f, 0.75f, 0.55f), 0.7f, new Color(0.8f, 0.8f, 0.5f));
                    c.Feet = Mat("WorkBoots", new Color(0.12f, 0.08f, 0.05f), 0.4f);
                    c.FeetSole = Mat("Sole", new Color(0.03f, 0.03f, 0.03f), 0.2f);
                    break;

                case BodyOutfit.ParticipantJumpsuit:
                    c.Torso = c.Sleeves = c.Legs = Mat("Jumpsuit", new Color(0.55f, 0.56f, 0.55f), 0.15f);
                    c.Accent = Mat("JumpsuitSeam", new Color(0.35f, 0.36f, 0.36f), 0.2f);
                    c.Reflective = Mat("Wristband", new Color(0.9f, 0.9f, 0.88f), 0.4f);
                    c.Feet = c.Skin; // bose stopy
                    c.FeetSole = c.SkinDark;
                    break;

                default: // LabCoat
                    c.Torso = c.Sleeves = Mat("LabCoat", new Color(0.62f, 0.62f, 0.58f), 0.25f);
                    c.Accent = Mat("LabCoatShade", new Color(0.5f, 0.5f, 0.47f), 0.2f);
                    c.Legs = Mat("Trousers", new Color(0.13f, 0.14f, 0.17f), 0.2f);
                    c.Shirt = Mat("Shirt", new Color(0.55f, 0.66f, 0.8f), 0.2f);
                    c.Tie = Mat("Tie", new Color(0.35f, 0.07f, 0.08f), 0.35f);
                    c.Feet = Mat("Shoes", new Color(0.05f, 0.04f, 0.04f), 0.6f);
                    c.FeetSole = Mat("Sole", new Color(0.03f, 0.03f, 0.03f), 0.2f);
                    break;
            }
            return c;
        }

        // ───────────────────────────── Tułów ─────────────────────────────

        /// <summary>Układ tułowia: up = miednica → szyja, front = przód klatki piersiowej.</summary>
        private static void TorsoFrame(Skeleton s, out Vector3 up, out Vector3 front, out Vector3 right)
        {
            up = (s.Chest - s.Pelvis).normalized;
            front = Vector3.Cross(s.Right, up).normalized;
            right = Vector3.Cross(up, front).normalized;
        }

        /// <summary>Punkt na tułowiu: a = wysokość od miednicy (0..1), x = w prawo, f = do przodu od osi.</summary>
        private static Vector3 OnTorso(Skeleton s, float a, float x, float f)
        {
            TorsoFrame(s, out var up, out var front, out var right);
            return Vector3.Lerp(s.Pelvis, s.Chest, a) + right * x + front * f;
        }

        private static void BuildTorso(Transform body, Skeleton s, Palette c, BodySpec spec)
        {
            TorsoFrame(s, out var up, out var front, out var right);
            var flat = Quaternion.LookRotation(front, up);   // płaskie elementy na przodzie tułowia
            float length = Vector3.Distance(s.Pelvis, s.Chest);

            // Tułów (kapsuła spłaszczona w osi przód-tył) i barki
            Part(PrimitiveType.Capsule, "Torso", body, (s.Pelvis + s.Chest) * 0.5f, flat, new Vector3(0.4f, (length + 0.14f) / 2f, 0.24f), c.Torso);
            Part(PrimitiveType.Sphere, "Shoulder_R", body, s.ShoulderR, flat, Vector3.one * 0.115f, c.Sleeves);
            Part(PrimitiveType.Sphere, "Shoulder_L", body, s.ShoulderL, flat, Vector3.one * 0.115f, c.Sleeves);
            Part(PrimitiveType.Capsule, "Hips", body, s.Pelvis, Quaternion.LookRotation(front, right), new Vector3(0.22f, 0.2f, 0.24f), c.Legs);

            const float skin = 0.131f; // powierzchnia przodu tułowia od osi
            switch (spec.Outfit)
            {
                case BodyOutfit.LabCoat:
                    Part(PrimitiveType.Cube, "Shirt", body, OnTorso(s, 0.8f, 0, skin), flat, new Vector3(0.12f, 0.2f, 0.01f), c.Shirt);
                    Part(PrimitiveType.Cube, "Tie", body, OnTorso(s, 0.76f, 0, skin + 0.007f), flat, new Vector3(0.035f, 0.2f, 0.012f), c.Tie);
                    Part(PrimitiveType.Cube, "Tie_Knot", body, OnTorso(s, 0.93f, 0, skin + 0.01f), flat, new Vector3(0.04f, 0.035f, 0.02f), c.Tie);
                    Part(PrimitiveType.Cube, "Lapel_L", body, OnTorso(s, 0.79f, -0.068f, skin - 0.002f), flat * Quaternion.Euler(0, -16f, -12f), new Vector3(0.05f, 0.2f, 0.008f), c.Torso);
                    Part(PrimitiveType.Cube, "Lapel_R", body, OnTorso(s, 0.79f, 0.068f, skin - 0.002f), flat * Quaternion.Euler(0, 16f, 12f), new Vector3(0.05f, 0.2f, 0.008f), c.Torso);
                    Part(PrimitiveType.Cube, "BreastPocket", body, OnTorso(s, 0.68f, -0.12f, skin + 0.004f), flat, new Vector3(0.09f, 0.08f, 0.008f), c.Accent);
                    Part(PrimitiveType.Cylinder, "Pen", body, OnTorso(s, 0.75f, -0.1f, skin + 0.008f), flat, new Vector3(0.012f, 0.055f, 0.012f), c.Tie);
                    for (int i = 0; i < 3; i++)
                        Part(PrimitiveType.Sphere, $"Button{i}", body, OnTorso(s, 0.15f + i * 0.17f, 0.08f, skin + 0.004f), flat, Vector3.one * 0.018f, c.Accent);
                    Badge(body, s, c, spec.Badge, 0.62f, 0.12f, skin, new Vector2(0.065f, 0.09f), c.Paper);

                    // Poły fartucha na udach i pod miednicą
                    CoatFlap(body, s.HipR, s.KneeR, front, c.Torso);
                    CoatFlap(body, s.HipL, s.KneeL, front, c.Torso);
                    Part(PrimitiveType.Cube, "Coat_Back", body, s.Pelvis - up * 0.06f - front * 0.04f, flat, new Vector3(0.44f, 0.2f, 0.06f), c.Torso);
                    break;

                case BodyOutfit.TechOveralls:
                    // Odblaskowy pas przez klatkę, pas z narzędziami, naszywka z nazwą, zamek
                    Part(PrimitiveType.Cube, "ReflectiveBand", body, OnTorso(s, 0.62f, 0, skin + 0.002f), flat, new Vector3(0.4f, 0.04f, 0.012f), c.Reflective);
                    Part(PrimitiveType.Cube, "Zip", body, OnTorso(s, 0.5f, 0, skin + 0.004f), flat, new Vector3(0.012f, length * 0.9f, 0.01f), c.Detail);
                    Part(PrimitiveType.Cube, "Belt", body, OnTorso(s, 0.08f, 0, 0), flat, new Vector3(0.42f, 0.055f, 0.27f), c.Accent);
                    Part(PrimitiveType.Cube, "Belt_Buckle", body, OnTorso(s, 0.08f, 0, 0.137f), flat, new Vector3(0.05f, 0.04f, 0.01f), c.Reflective);
                    Part(PrimitiveType.Cube, "Pouch_R", body, OnTorso(s, 0.02f, 0.19f, 0.06f), flat, new Vector3(0.07f, 0.09f, 0.08f), c.Accent);
                    Part(PrimitiveType.Cube, "Pouch_L", body, OnTorso(s, 0.02f, -0.19f, 0.06f), flat, new Vector3(0.06f, 0.08f, 0.06f), c.Accent);
                    Part(PrimitiveType.Cylinder, "Radio", body, OnTorso(s, 0.04f, -0.2f, -0.02f), flat, new Vector3(0.05f, 0.06f, 0.04f), c.Detail);
                    Badge(body, s, c, spec.Badge, 0.8f, 0.11f, skin, new Vector2(0.11f, 0.035f), c.Paper);
                    break;

                case BodyOutfit.ParticipantJumpsuit:
                    // Szew pośrodku, kołnierz, numer na piersi i na plecach
                    Part(PrimitiveType.Cube, "Seam", body, OnTorso(s, 0.5f, 0, skin + 0.002f), flat, new Vector3(0.01f, length * 0.95f, 0.008f), c.Accent);
                    Part(PrimitiveType.Cube, "Collar", body, OnTorso(s, 0.97f, 0, 0.02f), flat, new Vector3(0.16f, 0.04f, 0.15f), c.Accent);
                    NumberText(body, OnTorso(s, 0.68f, -0.1f, skin + 0.006f), Quaternion.LookRotation(-front, up), new Vector2(0.12f, 0.1f), spec.Badge);
                    NumberText(body, OnTorso(s, 0.62f, 0, -skin - 0.018f), Quaternion.LookRotation(front, up), new Vector2(0.24f, 0.2f), spec.Badge);
                    break;
            }
        }

        private static void CoatFlap(Transform body, Vector3 hip, Vector3 knee, Vector3 front, Material coat)
        {
            Vector3 dir = (knee - hip).normalized;
            Vector3 center = hip + dir * 0.17f + Vector3.up * 0.07f;
            Part(PrimitiveType.Cube, "Coat_Flap", body, center, Quaternion.LookRotation(dir, Vector3.up),
                new Vector3(0.21f, 0.03f, 0.34f), coat);
        }

        private static void Badge(Transform body, Skeleton s, Palette c, string text, float a, float x, float skin, Vector2 size, Material plate)
        {
            if (string.IsNullOrEmpty(text)) return;
            TorsoFrame(s, out var up, out var front, out _);
            var flat = Quaternion.LookRotation(front, up);
            Part(PrimitiveType.Cube, "Badge", body, OnTorso(s, a, x, skin + 0.004f), flat, new Vector3(size.x, size.y, 0.006f), plate);
            Part(PrimitiveType.Cube, "Badge_Clip", body, OnTorso(s, a, x, skin + 0.004f) + up * (size.y / 2f + 0.006f), flat,
                new Vector3(0.02f, 0.015f, 0.01f), c.Detail);
            LabPropsBuilder.WorldText("Badge_Text", body, OnTorso(s, a, x, skin + 0.009f), Quaternion.LookRotation(-front, up),
                size * 0.85f, text, new Color(0.1f, 0.1f, 0.12f), null, FontStyles.Bold);
        }

        private static void NumberText(Transform body, Vector3 position, Quaternion rotation, Vector2 size, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            LabPropsBuilder.WorldText("Number", body, position, rotation, size, text, new Color(0.12f, 0.12f, 0.13f), null, FontStyles.Bold);
        }

        // ───────────────────────────── Głowa ─────────────────────────────

        private static void BuildHead(Transform body, Skeleton s, Palette c, BodySpec spec)
        {
            Quaternion q = s.Head;
            Vector3 h = s.HeadCenter;
            Vector3 P(float x, float y, float z) => h + q * new Vector3(x, y, z);

            // Szyja: od podstawy (Chest) do spodu głowy
            Vector3 neckTop = P(0, -0.09f, -0.02f);
            Limb("Neck", body, s.Chest, neckTop, 0.085f, c.Skin);

            Part(PrimitiveType.Sphere, "Head", body, h, q, new Vector3(0.18f, 0.23f, 0.21f), c.Skin);
            Part(PrimitiveType.Sphere, "Jaw", body, P(0, -0.06f, 0.03f), q, new Vector3(0.14f, 0.1f, 0.14f), c.Skin);
            Part(PrimitiveType.Cube, "Nose", body, P(0, -0.005f, 0.105f), q * Quaternion.Euler(-12f, 0, 0), new Vector3(0.022f, 0.045f, 0.028f), c.Skin);
            Part(PrimitiveType.Sphere, "Ear_R", body, P(0.09f, 0, 0), q, new Vector3(0.025f, 0.06f, 0.045f), c.Skin);
            Part(PrimitiveType.Sphere, "Ear_L", body, P(-0.09f, 0, 0), q, new Vector3(0.025f, 0.06f, 0.045f), c.Skin);
            // Rysy twarzy: łuk brwiowy, kości policzkowe, broda, powieki, usta
            Part(PrimitiveType.Capsule, "Face_Brow", body, P(0, 0.045f, 0.082f), q * Quaternion.Euler(0, 0, 90f), new Vector3(0.03f, 0.055f, 0.028f), c.Skin);
            foreach (float side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Sphere, "Face_Cheek", body, P(side * 0.048f, -0.018f, 0.068f), q, new Vector3(0.05f, 0.042f, 0.045f), c.Skin);
                Part(PrimitiveType.Sphere, "Face_Lid", body, P(side * 0.036f, 0.022f, 0.082f), q, new Vector3(0.036f, 0.026f, 0.026f), c.Skin);
            }
            Part(PrimitiveType.Sphere, "Face_Chin", body, P(0, -0.095f, 0.072f), q, new Vector3(0.05f, 0.04f, 0.045f), c.Skin);
            Part(PrimitiveType.Capsule, "Face_Lips", body, P(0, -0.06f, 0.09f), q * Quaternion.Euler(0, 0, 90f), new Vector3(0.022f, 0.024f, 0.018f), c.Skin);
            // Zamknięte oczy, brwi, usta
            Part(PrimitiveType.Cube, "Eye_R", body, P(0.038f, 0.025f, 0.094f), q, new Vector3(0.034f, 0.006f, 0.01f), c.SkinDark);
            Part(PrimitiveType.Cube, "Eye_L", body, P(-0.038f, 0.025f, 0.094f), q, new Vector3(0.034f, 0.006f, 0.01f), c.SkinDark);
            Part(PrimitiveType.Cube, "Brow_R", body, P(0.04f, 0.05f, 0.091f), q * Quaternion.Euler(0, 0, -6f), new Vector3(0.036f, 0.006f, 0.012f), c.Hair);
            Part(PrimitiveType.Cube, "Brow_L", body, P(-0.04f, 0.05f, 0.091f), q * Quaternion.Euler(0, 0, 6f), new Vector3(0.036f, 0.006f, 0.012f), c.Hair);
            Part(PrimitiveType.Cube, "Mouth", body, P(0, -0.058f, 0.093f), q, new Vector3(0.045f, 0.006f, 0.01f), c.SkinDark);

            switch (spec.Hair)
            {
                case HairStyle.Bald:
                    // Wieniec włosów z tyłu i po bokach
                    Part(PrimitiveType.Sphere, "Hair_Fringe", body, P(0, -0.005f, -0.025f), q, new Vector3(0.19f, 0.11f, 0.2f), c.Hair);
                    break;
                case HairStyle.Bun:
                    Part(PrimitiveType.Sphere, "Hair_Cap", body, P(0, 0.04f, -0.015f), q, new Vector3(0.195f, 0.17f, 0.215f), c.Hair);
                    Part(PrimitiveType.Sphere, "Hair_Bun", body, P(0, 0.06f, -0.11f), q, Vector3.one * 0.08f, c.Hair);
                    break;
                default:
                    Part(PrimitiveType.Sphere, "Hair_Cap", body, P(0, 0.045f, -0.012f), q, new Vector3(0.196f, 0.16f, 0.214f), c.Hair);
                    Part(PrimitiveType.Sphere, "Hair_Back", body, P(0, -0.02f, -0.05f), q, new Vector3(0.18f, 0.14f, 0.14f), c.Hair);
                    break;
            }

            if (spec.Glasses == GlassesMode.OnFace)
            {
                var glassMat = Mat("Lens", new Color(0.06f, 0.075f, 0.075f), 0.95f);
                Part(PrimitiveType.Cylinder, "Lens_R", body, P(0.038f, 0.02f, 0.104f), q * Quaternion.Euler(90f, 0, 0), new Vector3(0.042f, 0.002f, 0.036f), glassMat);
                Part(PrimitiveType.Cylinder, "Lens_L", body, P(-0.038f, 0.02f, 0.104f), q * Quaternion.Euler(90f, 0, 0), new Vector3(0.042f, 0.002f, 0.036f), glassMat);
                Part(PrimitiveType.Cube, "Glasses_Bridge", body, P(0, 0.024f, 0.106f), q, new Vector3(0.03f, 0.005f, 0.005f), c.Detail);
                Part(PrimitiveType.Cube, "Glasses_TempleR", body, P(0.087f, 0.022f, 0.05f), q, new Vector3(0.004f, 0.005f, 0.1f), c.Detail);
                Part(PrimitiveType.Cube, "Glasses_TempleL", body, P(-0.087f, 0.022f, 0.05f), q, new Vector3(0.004f, 0.005f, 0.1f), c.Detail);
            }
        }

        // ───────────────────────────── Ręce i nogi ─────────────────────────────

        private static void BuildArms(Transform body, Skeleton s, Palette c, BodySpec spec)
        {
            Arm("R", body, s.ShoulderR, s.ElbowR, s.WristR, c, spec, wristband: spec.Outfit == BodyOutfit.ParticipantJumpsuit);
            Arm("L", body, s.ShoulderL, s.ElbowL, s.WristL, c, spec, wristband: false);
        }

        private static void Arm(string side, Transform body, Vector3 shoulder, Vector3 elbow, Vector3 wrist, Palette c, BodySpec spec, bool wristband)
        {
            Limb($"Arm_{side}_Upper", body, shoulder, elbow, 0.11f, c.Sleeves);
            Part(PrimitiveType.Sphere, $"Elbow_{side}", body, elbow, Quaternion.identity, Vector3.one * 0.1f, c.Sleeves);
            Limb($"Arm_{side}_Fore", body, elbow, wrist, 0.095f, c.Sleeves);

            Vector3 dir = (wrist - elbow).normalized;
            // Mankiet: fartuch – jaśniejszy brzeg, kombinezon roboczy – odblask
            if (spec.Outfit == BodyOutfit.LabCoat)
                Limb($"Cuff_{side}", body, wrist - dir * 0.03f, wrist, 0.105f, c.Accent);
            else if (spec.Outfit == BodyOutfit.TechOveralls)
                Limb($"Cuff_{side}", body, wrist - dir * 0.09f, wrist - dir * 0.06f, 0.104f, c.Reflective);
            if (wristband)
                Limb($"Wristband_{side}", body, wrist + dir * 0.005f, wrist + dir * 0.03f, 0.075f, c.Reflective);

            // Dłoń: śródręcze + palce (spłaszczone kapsuły) i kciuk
            var palm = Limb($"Hand_{side}", body, wrist + dir * 0.01f, wrist + dir * 0.09f, 0.07f, c.Skin);
            palm.transform.localScale = Vector3.Scale(palm.transform.localScale, new Vector3(1f, 1f, 0.5f));
            Vector3 thumbSide = Vector3.Cross(dir, Vector3.up).normalized * (side == "R" ? -1f : 1f);
            Limb($"Thumb_{side}", body, wrist + dir * 0.03f + thumbSide * 0.025f, wrist + dir * 0.07f + thumbSide * 0.045f, 0.022f, c.Skin);
            // Palce – lekko rozchylone i podkurczone
            for (int i = 0; i < 4; i++)
            {
                float spread = (i - 1.5f) * 0.017f;
                Vector3 knuckle = wrist + dir * 0.085f - thumbSide * spread;
                Vector3 middle = knuckle + dir * 0.034f - thumbSide * spread * 0.25f + Vector3.down * 0.006f;
                Limb($"Finger_{side}{i}_A", body, knuckle, middle, 0.019f, c.Skin);
                Limb($"Finger_{side}{i}_B", body, middle, middle + dir * 0.022f + Vector3.down * 0.014f, 0.016f, c.Skin);
            }
        }

        private static void BuildLegs(Transform body, Skeleton s, Palette c, BodySpec spec)
        {
            Leg("R", body, s.HipR, s.KneeR, s.AnkleR, s.ToeR, c, spec);
            Leg("L", body, s.HipL, s.KneeL, s.AnkleL, s.ToeL, c, spec);
        }

        private static void Leg(string side, Transform body, Vector3 hip, Vector3 knee, Vector3 ankle, Vector3 toe, Palette c, BodySpec spec)
        {
            Limb($"Leg_{side}_Thigh", body, hip, knee, 0.15f, c.Legs);
            Part(PrimitiveType.Sphere, $"Knee_{side}", body, knee, Quaternion.identity, Vector3.one * 0.14f, c.Legs);
            Limb($"Leg_{side}_Shin", body, knee, ankle, 0.125f, c.Legs);

            Vector3 shinUp = (knee - ankle).normalized;
            if (spec.Outfit == BodyOutfit.TechOveralls)
                Limb($"Leg_{side}_Band", body, Vector3.Lerp(knee, ankle, 0.55f), Vector3.Lerp(knee, ankle, 0.63f), 0.133f, c.Reflective);

            // Stopa / but: oś wzdłuż palców, „góra” buta w stronę kolana
            Vector3 toeDir = toe.normalized;
            var rot = Quaternion.LookRotation(toeDir, shinUp);
            bool barefoot = spec.Outfit == BodyOutfit.ParticipantJumpsuit;
            if (barefoot)
            {
                Limb($"Ankle_{side}", body, ankle + shinUp * 0.03f, ankle, 0.08f, c.Skin);
                Part(PrimitiveType.Capsule, $"Foot_{side}", body, ankle + toeDir * 0.07f - shinUp * 0.02f, rot * Quaternion.Euler(90f, 0, 0),
                    new Vector3(0.08f, 0.12f, 0.05f), c.Skin);
            }
            else
            {
                bool boots = spec.Outfit == BodyOutfit.TechOveralls;
                var size = boots ? new Vector3(0.11f, 0.11f, 0.28f) : new Vector3(0.095f, 0.08f, 0.25f);
                Vector3 center = ankle + toeDir * 0.07f - shinUp * 0.02f;
                Part(PrimitiveType.Cube, $"Shoe_{side}", body, center, rot, size, c.Feet);
                Part(PrimitiveType.Cube, $"Sole_{side}", body, center + rot * Vector3.down * (size.y / 2f), rot, new Vector3(size.x + 0.008f, 0.02f, size.z + 0.01f), c.FeetSole);
                if (boots) Limb($"BootTop_{side}", body, ankle, ankle + shinUp * 0.12f, 0.135f, c.Feet);
            }
        }

        // ───────────────────────────── Rekwizyty obok ─────────────────────────────

        private static void BuildFloorProps(Transform body, Skeleton s, Palette c, BodySpec spec, Materials m)
        {
            // Pozycje obok lewej dłoni (pozy siedzące) albo obok tułowia (leżąca)
            Vector3 nearHand = new Vector3(s.WristL.x - 0.12f, 0f, s.WristL.z + 0.22f);

            if (spec.Glasses == GlassesMode.OnFloor)
            {
                var glasses = Group("Glasses", body, nearHand + new Vector3(-0.02f, 0.004f, 0.08f), 30f);
                var lens = Mat("Lens", new Color(0.06f, 0.075f, 0.075f), 0.95f);
                Part(PrimitiveType.Cylinder, "Lens_L", glasses, new Vector3(-0.035f, 0, 0), Quaternion.identity, new Vector3(0.045f, 0.002f, 0.04f), lens);
                Part(PrimitiveType.Cylinder, "Lens_R", glasses, new Vector3(0.035f, 0, 0), Quaternion.identity, new Vector3(0.045f, 0.002f, 0.04f), lens);
                Part(PrimitiveType.Cube, "Bridge", glasses, new Vector3(0, 0.002f, 0), Quaternion.identity, new Vector3(0.03f, 0.005f, 0.006f), c.Detail);
                Part(PrimitiveType.Cube, "Temple_L", glasses, new Vector3(-0.06f, 0.002f, -0.05f), Quaternion.Euler(0, -8f, 0), new Vector3(0.005f, 0.005f, 0.1f), c.Detail);
                Part(PrimitiveType.Cube, "Temple_R", glasses, new Vector3(0.06f, 0.002f, -0.05f), Quaternion.Euler(0, 35f, 0), new Vector3(0.005f, 0.005f, 0.1f), c.Detail);
            }

            if (spec.Clipboard)
            {
                var board = Group("Clipboard", body, new Vector3(s.WristL.x - 0.22f, 0f, s.WristL.z - 0.02f), 15f);
                Part(PrimitiveType.Cube, "Board", board, new Vector3(0, 0.005f, 0), Quaternion.identity, new Vector3(0.23f, 0.01f, 0.32f), Mat("Cardboard", new Color(0.5f, 0.38f, 0.25f), 0.1f));
                Part(PrimitiveType.Cube, "Sheet", board, new Vector3(0, 0.0115f, -0.01f), Quaternion.identity, new Vector3(0.21f, 0.003f, 0.28f), c.Paper);
                Part(PrimitiveType.Cube, "Clip", board, new Vector3(0, 0.017f, 0.14f), Quaternion.identity, new Vector3(0.08f, 0.012f, 0.03f), m.Steel);
            }

            if (spec.Flashlight)
            {
                // Latarka wypadła z ręki i wciąż świeci wzdłuż podłogi.
                var torch = Group("Flashlight", body, nearHand + new Vector3(0.05f, 0.025f, 0.02f), 40f);
                Part(PrimitiveType.Cylinder, "Torch_Body", torch, Vector3.zero, Quaternion.Euler(90f, 0, 0), new Vector3(0.035f, 0.08f, 0.035f), c.Detail);
                Part(PrimitiveType.Cylinder, "Torch_Head", torch, new Vector3(0, 0, 0.09f), Quaternion.Euler(90f, 0, 0), new Vector3(0.05f, 0.02f, 0.05f), c.Detail);
                Part(PrimitiveType.Cylinder, "Torch_Lens", torch, new Vector3(0, 0, 0.111f), Quaternion.Euler(90f, 0, 0), new Vector3(0.042f, 0.002f, 0.042f),
                    Mat("TorchLens", new Color(1f, 0.95f, 0.8f), 0.9f, new Color(1f, 0.92f, 0.75f) * 3f));
                var lightGo = new GameObject("Torch_Light");
                lightGo.transform.SetParent(torch, false);
                lightGo.transform.localPosition = new Vector3(0, 0, 0.12f);
                lightGo.transform.localRotation = Quaternion.Euler(4f, 0, 0);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.9f, 0.72f);
                light.intensity = 2.5f;
                light.range = 4f;
                light.spotAngle = 40f;
                light.shadows = LightShadows.None;
            }
        }

        private static Transform Group(string name, Transform parent, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        // ───────────────────────────── Collider i oglądanie ─────────────────────────────

        private static void AddColliderAndInspect(Transform body, Skeleton s, BodySpec spec)
        {
            // Collider na tułów i nogi (bez wyciągniętych rąk – nie blokują przejścia).
            var points = new List<Vector3> { s.Pelvis, s.Chest, s.HeadCenter, s.HipR, s.HipL, s.KneeR, s.KneeL, s.AnkleR, s.AnkleL, s.ShoulderR, s.ShoulderL };
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) bounds.Encapsulate(p);
            bounds.Expand(new Vector3(0.12f, 0.1f, 0.12f));
            // Od podłogi w górę; min. 0,45 m – wyżej niż stepOffset gracza (0,3 m), żeby nie dało się „wejść” na ciało.
            float height = Mathf.Max(bounds.max.y, 0.45f);
            var collider = body.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(bounds.center.x, height / 2f, bounds.center.z);
            collider.size = new Vector3(bounds.size.x, height, bounds.size.z);

            if (string.IsNullOrEmpty(spec.InspectText)) return;
            var readable = body.gameObject.AddComponent<Gameplay.ReadableNote>();
            var so = new UnityEditor.SerializedObject(readable);
            so.FindProperty("prompt").stringValue = "Obejrzyj ciało";
            so.FindProperty("text").stringValue = spec.InspectText;
            so.FindProperty("countsAsStoryNote").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ───────────────────────────── Prymitywy ─────────────────────────────

        private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Kapsuła między dwoma punktami (staw → staw), z lekką zakładką w stawach.</summary>
        private static GameObject Limb(string name, Transform parent, Vector3 from, Vector3 to, float diameter, Material material)
        {
            Vector3 dir = to - from;
            float length = dir.magnitude + diameter * 0.5f;
            var rotation = dir.sqrMagnitude > 1e-8f ? Quaternion.FromToRotation(Vector3.up, dir.normalized) : Quaternion.identity;
            return Part(PrimitiveType.Capsule, name, parent, (from + to) * 0.5f, rotation, new Vector3(diameter, length / 2f, diameter), material);
        }
    }
}
