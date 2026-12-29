using System;
using QuantumRoom.Gameplay;
using UnityEngine;

namespace QuantumRoom.EditorTools
{
    /// <summary>Parametry jednej komory (sceny) budowanej przez <see cref="Lab01SceneBuilder.BuildLab"/>.</summary>
    internal sealed class LabConfig
    {
        public string Name;
        public string ScenePath;
        public string ExperimentPath;
        /// <summary>Ustawia pola nowo tworzonego assetu eksperymentu (istniejący asset nie jest zmieniany).</summary>
        public Action<ExperimentDefinition> ConfigureNewExperiment;
        /// <summary>Scena ładowana po ekranie końcowym; null = koniec gry (Esc → menu).</summary>
        public string NextScene;
        public string EndMessage;
        /// <summary>null = domyślne wpisy z AtmosphereDirector.</summary>
        public string[] AmbientLog;
        public string[] EventLog;
        public Color CeilingLightColor = new Color(0.75f, 0.85f, 1f);
        /// <summary>Napis na ścianie (w polu widzenia po przebudzeniu); null = brak.</summary>
        public string WallMessage;
        /// <summary>Treść notatki do znalezienia w komorze (fabuła + ukryta wskazówka); null = brak notatki.</summary>
        public string NoteText;
        /// <summary>Ciało w komorze (strój, poza, wygląd, miejsce, tekst po obejrzeniu); null = brak.</summary>
        public BodySpec Body;

        /// <summary>
        /// true = zamiast komputera fizyczne stanowisko: sfera Blocha + kafelki bramek + przycisk POMIAR.
        /// Tylko dla 1 kubitu i zamka AllShotsMatch.
        /// </summary>
        public bool TileStation;

        /// <summary>true = komputer kwantowy (kriostat „żyrandol”) z konsolą w motywie Q-CORE zamiast biurka z monitorami.</summary>
        public bool QuantumCore;

        /// <summary>Na ścianie zachodniej tablica z wyjaśnieniem macierzy tej bramki i zadaniami, które odblokowują pomiar (wymaga TileStation); null = brak.</summary>
        public MatrixGate? MatrixPuzzle;

        /// <summary>Czy w komorze stoi zwykłe biurko (kartki na blacie itp.).</summary>
        public bool HasDesk => !TileStation && !QuantumCore;

        /// <summary>Wygląd pomieszczenia: zestaw tekstur ścian/podłogi (Art/Textures) i kolor; null = domyślny.</summary>
        public RoomTheme Theme;
    }

    /// <summary>Tekstury i kolory pomieszczenia – każda komora wygląda inaczej.</summary>
    internal sealed class RoomTheme
    {
        public string WallSet = "Tiles133D";
        public Color WallColor = new Color(0.62f, 0.66f, 0.66f);
        public float WallMetallic;
        public float WallMetersPerTile = 1.8f;
        public string FloorSet = "Tiles141";
        public Color FloorColor = new Color(0.55f, 0.54f, 0.52f);
        public float FloorMetallic;
        public Color CeilingColor = new Color(0.42f, 0.42f, 0.43f);
    }

    internal static class LabConfigs
    {
        public static readonly LabConfig Lab01 = new LabConfig
        {
            Name = "Lab01",
            WallMessage = "ON WYBIERA\nPRZY POMIARZE",
            NoteText =
                "Obudziłem się tutaj. Nie pamiętam, jak.\n\n" +
                "Ekran każe mierzyć. Za pierwszym razem: 1. Zmierzyłem jeszcze raz – 1. I jeszcze raz – 1.\n\n" +
                "Jakby kubit się „zdecydował” i już nie chciał zmienić zdania.\n" +
                "Może pomiar nie odczytuje wyniku, tylko go tworzy?\n\n" +
                "Trzeba przygotować układ od nowa, a nie mierzyć w kółko.\n\n" +
                "— 07",
            ScenePath = Lab01SceneBuilder.ScenePath,
            ExperimentPath = "Assets/_Project/Data/Experiments/Exp01_Superposition.asset",
            ConfigureNewExperiment = null, // wartości domyślne ExperimentDefinition = eksperyment 01
            NextScene = "Lab02",
            EndMessage =
                "EKSPERYMENT 01 ZAKOŃCZONY\n\n" +
                "Superpozycja: przed pomiarem kubit opisują obie amplitudy naraz.\n" +
                "Pomiar daje jeden wynik i niszczy superpozycję.\n\n" +
                "<size=60%>Przechodzenie do komory 02…</size>",
        };

        public static readonly LabConfig Lab02 = new LabConfig
        {
            Name = "Lab02",
            WallMessage = "SZCZĘŚCIE\nTO NIE PEWNOŚĆ",
            NoteText =
                "Drzwi chcą trzech jedynek z rzędu.\n\n" +
                "H dało mi 1, 0, 1. Potem 0, 1, 1. Za każdym razem prawie.\n" +
                "Szansa to tylko jedna ósma. Szczęście się kończy.\n\n" +
                "Musi istnieć bramka, która nie zgaduje – która po prostu odwraca 0 w 1.\n\n" +
                "Słyszę za ścianą kroki. Nikogo tam nie ma.\n\n" +
                "— 07",
            ScenePath = Lab01SceneBuilder.Lab02ScenePath,
            ExperimentPath = "Assets/_Project/Data/Experiments/Exp02_GateX.asset",
            ConfigureNewExperiment = ConfigureExperiment02,
            NextScene = "Lab03",
            EndMessage =
                "EKSPERYMENT 02 ZAKOŃCZONY\n\n" +
                "Bramka X zamienia |0⟩ na |1⟩ – wynik jest pewny.\n" +
                "Superpozycja daje tylko prawdopodobieństwo.\n\n" +
                "<size=60%>Przechodzenie do komory 03…</size>",
            CeilingLightColor = new Color(1f, 0.85f, 0.7f),
            // Komora 02: stanowisko kafelkowe; ciepły, beżowy beton
            TileStation = true,
            MatrixPuzzle = MatrixGate.X,
            Theme = new RoomTheme { WallSet = "Concrete034", WallColor = new Color(0.7f, 0.62f, 0.52f), WallMetersPerTile = 2.5f, FloorSet = "Tiles141", FloorColor = new Color(0.5f, 0.45f, 0.4f), CeilingColor = new Color(0.45f, 0.42f, 0.38f) },
            AmbientLog = new[]
            {
                "[03:20:02] Komora 02: aktywna",
                "[03:20:15] Uczestnik 08: wszedł",
                "[03:20:40] Edytor obwodów: odblokowany",
                "[03:21:05] Drzwi D-2: wymagane 1 × 3",
                "[03:21:30] Kubit q0: reset do |0⟩",
                "[03:22:10] Sesja 07: dane niekompletne",
                "[03:22:45] Kamera K-4: brak sygnału",
            },
            EventLog = new[]
            {
                "[--:--:--] ODTWARZANIE: SESJA 07 / KOMORA 02",
                "[01:31:02] UCZESTNIK 07: obwód H",
                "[01:31:09] UCZESTNIK 07: wyniki 1 0 1",
                "[01:31:20] UCZESTNIK 07: wyniki 0 1 1",
                "[01:31:34] UCZESTNIK 07: to kwestia szczęścia",
                "[01:32:50] SESJA 07: NIE UKOŃCZONO",
            },
        };

        public static readonly LabConfig Lab03 = new LabConfig
        {
            Name = "Lab03",
            WallMessage = "TO NIE JEST\nMONETA",
            NoteText =
                "H, a potem drugie H – i ZAWSZE 0.\n\n" +
                "Gdyby H rzucało monetą, drugi rzut znów dawałby 50/50. A nie daje.\n" +
                "Czyli przed pomiarem nie ma żadnej monety. Są amplitudy, które mogą się znieść.\n\n" +
                "Kiedy mierzę w środku, wszystko się psuje. Pomiar zabija to, co się dzieje między bramkami.\n\n" +
                "Drzwi wciąż zamknięte. W komorze 01 ktoś się budzi.\n" +
                "Jeśli to czytasz: NIE MIERZ W ŚRODKU.\n\n" +
                "— 07",
            // Uczestnik 07 – „nie opuścił komory 03”. Leży twarzą do ziemi, ręka wyciągnięta w stronę drzwi.
            Body = new BodySpec
            {
                Outfit = BodyOutfit.ParticipantJumpsuit,
                Pose = BodyPose.LyingReaching,
                Hair = HairStyle.Short,
                HairColor = new Color(0.12f, 0.09f, 0.07f),
                SkinColor = new Color(0.6f, 0.5f, 0.45f),
                Badge = "07",
                Position = new Vector3(-1.5f, 0f, -0.95f), // z dala od tablicy z macierzą, żeby dało się do niej podejść
                Yaw = 20f,
                InspectText =
                    "KOMBINEZON UCZESTNIKA · NUMER 07\n" +
                    "Opaska na nadgarstku: SESJA 07 · KOMORY 01 → 03\n\n" +
                    "Palce zaciśnięte na skrawku papieru. Na nim, wydrapane paznokciem:\n\n" +
                    "„H · H = 0\n" +
                    "pomiar w środku = 50/50\n" +
                    "nie mierz w środku”\n\n" +
                    "Wyciągnięta ręka wskazuje drzwi. Nie zdążył.",
            },
            ScenePath = Lab01SceneBuilder.Lab03ScenePath,
            ExperimentPath = "Assets/_Project/Data/Experiments/Exp03_Interference.asset",
            ConfigureNewExperiment = ConfigureExperiment03,
            NextScene = "Lab04",
            EndMessage =
                "EKSPERYMENT 03 ZAKOŃCZONY\n\n" +
                "H, potem H = brak zmiany: amplitudy mogą się znosić (interferencja).\n" +
                "Superpozycja to nie ukryty los – pomiar w środku niszczy interferencję.\n\n" +
                "<size=60%>Przechodzenie do komory 04…</size>",
            CeilingLightColor = new Color(0.8f, 0.75f, 1f),
            // Komora 03: stanowisko kafelkowe; brudne fioletowoszare kafle, betonowa podłoga
            TileStation = true,
            MatrixPuzzle = MatrixGate.H,
            Theme = new RoomTheme { WallSet = "Tiles133D", WallColor = new Color(0.5f, 0.45f, 0.55f), FloorSet = "Concrete034", FloorColor = new Color(0.35f, 0.33f, 0.36f), CeilingColor = new Color(0.3f, 0.28f, 0.32f) },
            AmbientLog = new[]
            {
                "[03:40:11] Komora 03: aktywna",
                "[03:40:20] Uczestnik 08: wszedł",
                "[03:40:52] Krok 1 obwodu: zablokowany (H)",
                "[03:41:15] Moduł pomiaru pośredniego: OK",
                "[03:41:40] Drzwi D-3: wymagane 0 × 3",
                "[03:42:30] Sesja 07: ostatni zapis – komora 03",
                "[03:43:05] Kamera K-6: obraz zamrożony",
            },
            EventLog = new[]
            {
                "[--:--:--] ODTWARZANIE: SESJA 07 / KOMORA 03",
                "[02:04:10] UCZESTNIK 07: H → X  wyniki 0 1 1",
                "[02:04:31] UCZESTNIK 07: H → M → X  wyniki 1 0 0",
                "[02:05:02] UCZESTNIK 07: wynik losuje się przy H",
                "[02:05:03] UCZESTNIK 07: musi się losować przy H",
                "[02:07:45] SESJA 07: UCZESTNIK NIE OPUŚCIŁ KOMORY",
            },
        };

        public static readonly LabConfig Lab04 = new LabConfig
        {
            Name = "Lab04",
            WallMessage = "ZAPISALI WYNIK\nZANIM ZMIERZYŁEM",
            NoteText =
                "To mój charakter pisma.\n" +
                "Nie pamiętam, żebym to pisał.\n\n" +
                "„Pojedynczy wynik kłamie. Rozkład nie.\n" +
                "Obróć kubit tak, żeby jedynka wypadała tak często, jak chcą drzwi –\n" +
                "a potem mierz wiele razy i patrz na histogram, nie na jedną liczbę.”\n\n" +
                "Data na dole kartki: jutro.\n\n" +
                "— 08",
            ScenePath = Lab01SceneBuilder.Lab04ScenePath,
            ExperimentPath = "Assets/_Project/Data/Experiments/Exp04_Distribution.asset",
            ConfigureNewExperiment = ConfigureExperiment04,
            NextScene = "Lab05",
            EndMessage =
                "EKSPERYMENT 04 ZAKOŃCZONY\n\n" +
                "Pojedynczy pomiar jest losowy – rozkład wyników już nie.\n" +
                "Amplitudy wyznaczają prawdopodobieństwa, a seria pomiarów je odsłania.\n\n" +
                "<size=60%>Przechodzenie do komory 05…</size>",
            CeilingLightColor = new Color(0.6f, 1f, 0.9f),
            // Komora 04: przemysłowy bunkier – panele metalowe w odcieniu morskim
            Theme = new RoomTheme { WallSet = "Metal038", WallColor = new Color(0.4f, 0.55f, 0.52f), WallMetallic = 0.5f, WallMetersPerTile = 1.2f, FloorSet = "Tiles141", FloorColor = new Color(0.4f, 0.45f, 0.44f) },
            AmbientLog = new[]
            {
                "[04:00:02] Komora 04: aktywna",
                "[04:00:10] Uczestnik 08: wszedł",
                "[04:00:31] Moduł obrotu R (60°): skalibrowany",
                "[04:01:02] Drzwi D-4: analiza rozkładu, 60 prób",
                "[04:01:40] Archiwum sesji 01–07: zamknięte",
                "[04:02:05] Komora 01: przygotowanie w toku",
            },
            EventLog = new[]
            {
                "[--:--:--] ODTWARZANIE: SESJA 08 / KOMORA 04",
                "[04:02:11] UCZESTNIK 08: seria pomiarów",
                "[04:02:12] UCZESTNIK 08: wynik zgodny z przewidywaniem",
                "[04:02:12] SYSTEM: przewidywanie zapisano PRZED pomiarem",
                "[04:03:00] SESJA 09: przygotowanie komory 01",
                "[04:03:01] UCZESTNIK 09: budzenie…",
            },
        };

        public static readonly LabConfig Lab05 = new LabConfig
        {
            Name = "Lab05",
            WallMessage = "ZEGAR SIĘ\nODWRÓCIŁ",
            NoteText =
                "NOTATKA SERWISOWA – Q-LAB\n\n" +
                "1. Po każdej sesji skalibrować fazę zegarów komór.\n" +
                "2. Uczestnicy nie powinni zauważać rozbieżności czasu.\n" +
                "3. Jeśli zauważą – nie korygować. Kontynuować eksperyment.\n\n" +
                "Uwaga techniczna: Z nie zmienia prawdopodobieństw, tylko znak amplitudy.\n" +
                "Pomiar tego nie widzi. Interferencja (H … H) – owszem.\n\n" +
                "— Operator nocny",
            // Operator nocny – technik w kombinezonie roboczym, pod ścianą zachodnią, latarka wciąż świeci.
            Body = new BodySpec
            {
                Outfit = BodyOutfit.TechOveralls,
                Pose = BodyPose.SittingSlumped,
                Hair = HairStyle.Bald,
                HairColor = new Color(0.45f, 0.43f, 0.41f),
                SkinColor = new Color(0.45f, 0.34f, 0.28f),
                Flashlight = true,
                Badge = "OPERATOR",
                Position = new Vector3(-2.47f, 0f, 1.4f),
                Yaw = 90f,
                InspectText =
                "NASZYWKA: Q-LAB · OPERATOR NOCNY\n" +
                "Dostęp: komory 01–07, sterownia\n\n" +
                "Latarka obok wciąż świeci. W kieszeni kombinezonu złożona kartka:\n\n" +
                "„Kalibracja fazy nr 412. Zegar komory znów cofnął się o 3 minuty 12 sekund.\n" +
                "Nie zgłaszam. Ostatni, który zgłosił, obudził się następnego dnia w komorze 01\n" +
                "– jako uczestnik.”\n\n" +
                "Zegarek na jego ręce stoi. Wskazuje tę samą godzinę, co zegar na ścianie.",
            },
            ScenePath = Lab01SceneBuilder.Lab05ScenePath,
            ExperimentPath = "Assets/_Project/Data/Experiments/Exp05_Phase.asset",
            ConfigureNewExperiment = ConfigureExperiment05,
            NextScene = "Lab06",
            EndMessage =
                "EKSPERYMENT 05 ZAKOŃCZONY\n\n" +
                "Faza to znak amplitudy – pomiar jej nie widzi, ale interferencja tak.\n" +
                "H · Z · H = X: niewidoczna zmiana zamieniła się w pewny wynik.\n\n" +
                "<size=60%>Przechodzenie do komory 06…</size>",
            CeilingLightColor = new Color(1f, 0.6f, 0.6f),
            // Komora 05: stanowisko kafelkowe; surowy, czerwonawy beton i metalowa krata na podłodze
            TileStation = true,
            Theme = new RoomTheme { WallSet = "Concrete034", WallColor = new Color(0.5f, 0.36f, 0.33f), WallMetersPerTile = 2.5f, FloorSet = "Metal038", FloorColor = new Color(0.42f, 0.4f, 0.4f), FloorMetallic = 0.5f, CeilingColor = new Color(0.25f, 0.2f, 0.2f) },
            AmbientLog = new[]
            {
                "[05:00:03] Komora 05: aktywna",
                "[05:00:12] Uczestnik 08: wszedł",
                "[05:00:40] Obwód D-5: H [ … ] H – zablokowany",
                "[05:01:15] Drzwi D-5: wymagane 1 × 3",
                "[05:01:50] Zegar systemowy: korekta fazy",
                "[05:02:30] Komora 01: uczestnik 09 obecny",
            },
            EventLog = new[]
            {
                "[--:--:--] SYSTEM: znacznik czasu niespójny",
                "[05:10:00] UCZESTNIK 08: H → Z → H",
                "[05:10:00] UCZESTNIK 08: wyniki 1 1 1",
                "[05:10:00] SYSTEM: zapis sprzed 3 min 12 s",
                "[05:10:02] SYSTEM: faza zegara odwrócona",
                "[05:10:02] SYSTEM: kontynuuj eksperyment",
            },
        };

        public static readonly LabConfig Lab06 = new LabConfig
        {
            Name = "Lab06",
            WallMessage = "KTO JEST\nUCZESTNIKIEM 09?",
            NoteText =
                "Słyszę go przez ścianę.\n\n" +
                "Uczestnik 09 robi dokładnie to, co ja – w tej samej sekundzie.\n" +
                "Kiedy ja mierzę 1, on też mierzy 1. Kiedy ja 0 – on 0.\n" +
                "Nasze wyniki są losowe, a jednak zawsze takie same.\n\n" +
                "Najpierw superpozycja (H), potem jeden kubit steruje drugim (CX).\n" +
                "Tak to zrobili. Tak nas połączyli.\n\n" +
                "Czy on jest mną? Czy to ja jestem nim?\n\n" +
                "— 08",
            ScenePath = Lab01SceneBuilder.Lab06ScenePath,
            ExperimentPath = "Assets/_Project/Data/Experiments/Exp06_Entanglement.asset",
            ConfigureNewExperiment = ConfigureExperiment06,
            NextScene = "Lab07",
            EndMessage =
                "EKSPERYMENT 06 ZAKOŃCZONY\n\n" +
                "H, potem CX: dwa kubity w stanie |Φ+⟩. Każdy wynik z osobna jest losowy,\n" +
                "ale zawsze są takie same – to splątanie.\n\n" +
                "<size=60%>Przechodzenie do komory 07…</size>",
            CeilingLightColor = new Color(0.7f, 0.8f, 1f),
            // Komora 06: chłodne niebieskie kafle, ciemna podłoga
            Theme = new RoomTheme { WallSet = "Tiles133D", WallColor = new Color(0.42f, 0.52f, 0.66f), FloorSet = "Tiles141", FloorColor = new Color(0.25f, 0.27f, 0.3f), CeilingColor = new Color(0.3f, 0.33f, 0.38f) },
            AmbientLog = new[]
            {
                "[06:00:00] Komora 06: aktywna",
                "[06:00:09] Uczestnik 08: wszedł",
                "[06:00:30] Rejestr: 2 kubity (q0, q1)",
                "[06:00:55] Bramka CX: skalibrowana",
                "[06:01:20] Drzwi D-6: czujniki q0 i q1",
                "[06:02:00] Komora 01: uczestnik 09 – eksperyment 01",
            },
            EventLog = new[]
            {
                "[--:--:--] KORELACJA SESJI 08 ↔ 09",
                "[06:03:01] UCZESTNIK 08: wynik 1",
                "[06:03:01] UCZESTNIK 09: wynik 1",
                "[06:03:04] UCZESTNIK 08: wynik 0",
                "[06:03:04] UCZESTNIK 09: wynik 0",
                "[06:03:05] SYSTEM: uczestnicy splątani",
            },
        };

        public static readonly LabConfig Lab07 = new LabConfig
        {
            Name = "Lab07",
            WallMessage = "WYJŚCIE TEŻ\nJEST POMIAREM",
            NoteText =
                "PROTOKÓŁ Q-LAB / PĘTLA\n\n" +
                "Uczestnik, który ukończy komorę 07, otrzymuje dostęp do wyjścia.\n" +
                "Jego pomiary zostają zapisane jako warunki początkowe następnej sesji.\n" +
                "Następny uczestnik budzi się w komorze 01.\n\n" +
                "Orakulum wolno zapytać tylko raz. Klasyczny umysł potrzebuje dwóch pytań.\n" +
                "Superpozycja wejść + faza zwrócona przez orakulum = jedna odpowiedź.\n\n" +
                "Na marginesie, ręcznie, moim pismem:\n" +
                "„Nie budźcie dziewiątego.”",
            // Kierownik eksperymentu – fartuch, okulary na twarzy, głowa odchylona na ścianę, podkładka obok.
            Body = new BodySpec
            {
                Outfit = BodyOutfit.LabCoat,
                Pose = BodyPose.SittingHeadBack,
                Hair = HairStyle.Bun,
                HairColor = new Color(0.62f, 0.6f, 0.58f),
                SkinColor = new Color(0.7f, 0.63f, 0.58f),
                Glasses = GlassesMode.OnFace,
                Clipboard = true,
                Badge = "Q-LAB\nDR H. VOSS\nKIEROWNIK",
                Position = new Vector3(2.47f, 0f, -0.2f),
                Yaw = -90f,
                InspectText =
                "IDENTYFIKATOR: Q-LAB · DR H. VOSS · KIEROWNIK EKSPERYMENTU\n\n" +
                "Na podkładce obok ręki:\n\n" +
                "„Pętla jest stabilna. Każdy uczestnik kończy komorę 07,\n" +
                "a jego wyniki przygotowują stan początkowy następnego.\n" +
                "Nie da się jej zatrzymać od środka. Można ją tylko zmierzyć.”\n\n" +
                "Niżej, innym, drżącym pismem:\n" +
                "„08 – jeśli to czytasz, to znaczy, że jesteś już w środku.”",
            },
            ScenePath = Lab01SceneBuilder.Lab07ScenePath,
            ExperimentPath = "Assets/_Project/Data/Experiments/Exp07_Oracle.asset",
            ConfigureNewExperiment = ConfigureExperiment07,
            NextScene = null,
            EndMessage =
                "EKSPERYMENT 07 ZAKOŃCZONY\n\n" +
                "Jedno zapytanie zamiast dwóch – algorytm Deutscha.\n" +
                "Superpozycja, interferencja, faza i splątanie razem dają przewagę kwantową.\n\n" +
                "<size=75%>Drzwi wyjściowe Q-LAB: otwarte.\nUczestnik 09 rozpoczyna eksperyment 01.</size>\n\n" +
                "<size=60%>Koniec wersji v0.7   ·   [Esc] menu główne</size>",
            CeilingLightColor = new Color(0.9f, 0.9f, 0.95f),
            // Komora 07: komputer kwantowy (kriostat „żyrandol” + konsola Q-CORE) zamiast zwykłego biurka
            QuantumCore = true,
            // Komora 07: ciemne panele metalowe, betonowa podłoga – wnętrze maszyny
            Theme = new RoomTheme { WallSet = "Metal038", WallColor = new Color(0.32f, 0.33f, 0.36f), WallMetallic = 0.6f, WallMetersPerTile = 1.2f, FloorSet = "Concrete034", FloorColor = new Color(0.3f, 0.3f, 0.31f), CeilingColor = new Color(0.2f, 0.2f, 0.22f) },
            AmbientLog = new[]
            {
                "[07:00:00] Komora 07: aktywna – ostatnia",
                "[07:00:08] Uczestnik 08: wszedł",
                "[07:00:31] Orakulum Uf: zaplombowane",
                "[07:01:00] Drzwi wyjściowe: 8 losowych skrzynek",
                "[07:01:30] Sesje 01–07: nie ukończyły komory 07",
                "[07:02:10] Komora 01: uczestnik 09 – pomiar",
            },
            EventLog = new[]
            {
                "[--:--:--] SYSTEM: analiza uczestnika 08",
                "[07:03:00] Komory 01–06: ukończone",
                "[07:03:00] Prognoza: komora 07 – nieukończona",
                "[07:03:01] SYSTEM: prognoza zapisana PRZED pomiarem",
                "[07:03:02] SYSTEM: każdą prognozę można zmierzyć",
                "[07:03:02] SYSTEM: zmierz ją",
            },
        };

        private static void ConfigureExperiment07(ExperimentDefinition d)
        {
            d.code = "EKSPERYMENT 07";
            d.title = "ORAKULUM";
            d.bootMessage = "Ostatnia komora. Orakulum Uf i końcowa bramka H są zaplombowane.";
            d.intro =
                "Uf to czarna skrzynka funkcji f: stała (f = 0 albo f = 1) albo zbalansowana (f(x) = x albo 1−x). " +
                "Zamek 8 razy podstawi losową skrzynkę: q0 ma dać 0 dla stałej i 1 dla zbalansowanej.\n" +
                "Klasycznie trzeba zapytać f(0) i f(1) – tu masz jedno zapytanie. Przygotuj kubity przed skrzynką. " +
                "Przycisk podglądu zmienia f.";
            d.stateSymbol = "|ψ⟩";
            d.qubitCount = 2;
            d.preparedCircuit = new GateStepData[0];
            d.lockedSuffix = new[] { new GateStepData(GateType.Uf, 1, 0), new GateStepData(GateType.H, 0) };
            d.playerCanEditCircuit = true;
            d.lockPreparedGates = true;
            d.allowedGates = new GateType[0];
            d.paletteItems = new[]
            {
                new PaletteItem(GateType.H, 0), new PaletteItem(GateType.H, 1),
                new PaletteItem(GateType.X, 0), new PaletteItem(GateType.X, 1),
            };
            d.maxGates = 5;
            d.lockMode = LockMode.OracleClassification;
            d.requiredShots = 8;
            d.hintAfterFailures = 2;
            d.hintText =
                "Wskazówka: przygotuj q0 w |+⟩ (H), a q1 w |−⟩ (najpierw X, potem H). " +
                "Skrzynka „odbije” wtedy f jako fazę na q0 – a ostatnia H zamieni fazę w wynik.";
        }

        private static void ConfigureExperiment06(ExperimentDefinition d)
        {
            d.code = "EKSPERYMENT 06";
            d.title = "SPLĄTANIE";
            d.bootMessage = "Rejestr rozszerzony do dwóch kubitów. Nowa bramka: CX.";
            d.intro =
                "Zamek ma dwa czujniki – po jednym na kubit. Otworzy się, gdy w 6 pomiarach oba kubity za każdym razem " +
                "dadzą ten sam wynik, a wśród wyników pojawią się i 00, i 11.\n" +
                "CX odwraca kubit docelowy (⊕), gdy kontrolny (●) jest 1. Obserwuj wskaźnik splątania.";
            d.stateSymbol = "|ψ⟩";
            d.qubitCount = 2;
            d.preparedCircuit = new GateStepData[0];
            d.lockedSuffix = new GateStepData[0];
            d.playerCanEditCircuit = true;
            d.allowedGates = new GateType[0];
            d.paletteItems = new[]
            {
                new PaletteItem(GateType.H, 0), new PaletteItem(GateType.H, 1),
                new PaletteItem(GateType.X, 0), new PaletteItem(GateType.X, 1),
                new PaletteItem(GateType.CX, 1, 0), new PaletteItem(GateType.CX, 0, 1),
            };
            d.maxGates = 5;
            d.lockMode = LockMode.Correlated;
            d.requiredShots = 6;
            d.hintAfterFailures = 2;
            d.hintText =
                "Wskazówka: H na q0 daje losowość. CX 0→1 sprawi, że q1 podąży za q0 – " +
                "w obu gałęziach superpozycji naraz. H na obu kubitach to dwie niezależne monety.";
        }

        private static void ConfigureExperiment05(ExperimentDefinition d)
        {
            d.code = "EKSPERYMENT 05";
            d.title = "FAZA";
            d.bootMessage = "Obwód H [ … ] H zablokowany. Możesz wstawiać bramki tylko w środek.";
            d.intro =
                "Zamek wymaga wyniku 1 w trzech kolejnych pomiarach. Pierwsza i ostatnia bramka H są stałe.\n" +
                "Nowa bramka Z zmienia znak amplitudy |1⟩ – sprawdź pod krokami, czy zmienia prawdopodobieństwa. " +
                "A potem zobacz, co z tą zmianą zrobi ostatnia H.";
            d.stateSymbol = "|ψ⟩";
            d.qubitCount = 1;
            d.preparedCircuit = new[] { new GateStepData(GateType.H, 0) };
            d.lockedSuffix = new[] { new GateStepData(GateType.H, 0) };
            d.playerCanEditCircuit = true;
            d.lockPreparedGates = true;
            d.allowedGates = new[] { GateType.Z, GateType.X, GateType.H };
            d.maxGates = 4;
            d.requiredResult = 1;
            d.requiredShots = 3;
            d.runCertainText =
                "Wyniki: {0}. Pewna jedynka ({1}%).\n" +
                "Po Z stan |−⟩ miał te same prawdopodobieństwa co |+⟩ (50/50) – różnił się tylko znakiem amplitudy, czyli fazą. " +
                "Pomiar fazy nie widzi, ale ostatnia H zamieniła ją w wynik: H·Z·H = X. Zamek odblokowany.";
            d.hintAfterFailures = 2;
            d.hintText =
                "Wskazówka: X niczego nie zmienia w |+⟩ (H·X·H daje 0). Szukaj bramki, która zmienia |+⟩ w |−⟩ – " +
                "to wciąż 50/50, ale ostatnia H potraktuje je zupełnie inaczej.";
        }

        private static void ConfigureExperiment04(ExperimentDefinition d)
        {
            d.code = "EKSPERYMENT 04";
            d.title = "ROZKŁAD";
            d.bootMessage = "Zamek analizuje serię 60 pomiarów. Nowa bramka: R (obrót o 60°).";
            d.intro =
                "Pojedynczy pomiar niczego nie dowodzi – zamek sprawdza rozkład. Potrzebuje około 75% jedynek " +
                "w serii 60 pomiarów (akceptuje 65–85%).\n" +
                "Bramki X i H dają tylko 0%, 50% albo 100%. Bramka R obraca stan o 60° – sprawdź w podglądzie, co dają kolejne obroty.";
            d.stateSymbol = "|ψ⟩";
            d.qubitCount = 1;
            d.preparedCircuit = new GateStepData[0];
            d.playerCanEditCircuit = true;
            d.allowedGates = new[] { GateType.R, GateType.X, GateType.H };
            d.maxGates = 4;
            d.requiredResult = 1;
            d.requiredShots = 60;
            d.lockMode = LockMode.Distribution;
            d.targetOneFraction = 0.75f;
            d.fractionTolerance = 0.10f;
            d.hintAfterFailures = 2;
            d.hintText = "Wskazówka: jeden obrót R daje 25% jedynek, trzy obroty – 100%. Ile obrotów potrzeba na 75%?";
        }

        private static void ConfigureExperiment03(ExperimentDefinition d)
        {
            d.code = "EKSPERYMENT 03";
            d.title = "INTERFERENCJA";
            d.bootMessage = "Edytor obwodów: pierwszy krok zablokowany przez system (H).";
            d.intro =
                "Kubit jest już w superpozycji |+⟩. Uczestnik 07 uznał, że w tej chwili wynik został " +
                "wylosowany i jest tylko ukryty – jak moneta pod dłonią.\n" +
                "Zamek wymaga wyniku 0 w trzech kolejnych pomiarach. Sprawdź, czy miał rację. " +
                "Nowy krok M mierzy kubit w środku obwodu.";
            d.stateSymbol = "|ψ⟩";
            d.qubitCount = 1;
            d.preparedCircuit = new[] { new GateStepData(GateType.H, 0) };
            d.playerCanEditCircuit = true;
            d.lockPreparedGates = true;
            d.allowedGates = new[] { GateType.X, GateType.H, GateType.M };
            d.maxGates = 4;
            d.requiredResult = 0;
            d.requiredShots = 3;
            d.runCertainText =
                "Wyniki: {0}. Pewne zero – za każdym razem ({1}%).\n" +
                "Druga bramka H sprawiła, że amplitudy stanu |1⟩ się zniosły, a |0⟩ dodały – to interferencja. " +
                "Gdyby po pierwszej H wynik był już wylosowany i ukryty, żadna bramka nie dałaby pewności. Zamek odblokowany.";
            d.hintAfterFailures = 2;
            d.hintText =
                "Wskazówka: w |+⟩ obie amplitudy są równe, więc X (zamiana |0⟩↔|1⟩) niczego nie zmienia. " +
                "Co zrobi z |+⟩ druga bramka H? I co się stanie, jeśli przed nią dasz M?";
        }

        private static void ConfigureExperiment02(ExperimentDefinition d)
        {
            d.code = "EKSPERYMENT 02";
            d.title = "BRAMKA X";
            d.bootMessage = "Edytor obwodów odblokowany. Kubit startuje w stanie |0⟩.";
            d.intro =
                "Zamek wymaga wyniku 1 w trzech kolejnych pomiarach – przy każdym obwód jest przygotowany od nowa.\n" +
                "Ułóż obwód z bramek na linii kubitu q0. Podgląd pokazuje stan po każdej bramce " +
                "i prawdopodobieństwa przed pomiarem.";
            d.stateSymbol = "|ψ⟩";
            d.qubitCount = 1;
            d.preparedCircuit = new GateStepData[0];
            d.playerCanEditCircuit = true;
            d.allowedGates = new[] { GateType.X, GateType.H };
            d.maxGates = 4;
            d.requiredResult = 1;
            d.requiredShots = 3;
            d.hintAfterFailures = 2;
            d.hintText = "Wskazówka: bramka H daje 50/50 – seria trzech jedynek to tylko 12,5%. " +
                         "Która bramka zamienia |0⟩ na |1⟩ z pewnością?";
        }
    }
}
