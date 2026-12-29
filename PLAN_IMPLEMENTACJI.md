# Quantum Room – plan implementacji

Plan na podstawie [opisgry.md](opisgry.md). Cel nadrzędny: najpierw **mały, grywalny prototyp** (sekcja 7 opisu), ale z architekturą, która bez przepisywania przyjmie później edytor obwodów (sekcja 5).

---

## 0. Decyzje techniczne

| Obszar | Wybór | Uzasadnienie |
|---|---|---|
| Silnik | Unity 6 LTS (6000.x) | aktualne LTS, długie wsparcie |
| Render pipeline | URP | tanie dynamiczne światła, post-processing (bloom monitorów, vignette, grain) |
| Wejście | Input System (nowy) | rebinding, łatwe akcje Interact/Back |
| Tekst/UI | uGUI + TextMeshPro | prosty World Space Canvas na monitorze, czcionka monospace |
| Kontroler FPP | własny, na `CharacterController` | mały skrypt, pełna kontrola (blokada ruchu przy komputerze) |
| Symulacja kwantowa | czysty C# (bez `MonoBehaviour`) | testowalna, niezależna od sceny, gotowa na bramki |
| Testy | Unity Test Framework (EditMode) | testy rdzenia kwantowego |
| Wersjonowanie | Git + Git LFS, `.gitignore` dla Unity | |

> **Uwaga – OneDrive:** projekt leży w folderze synchronizowanym przez OneDrive. Unity generuje tysiące plików w `Library/` i `Temp/`, co powoduje blokady plików i błędy importu. Zalecam utworzyć projekt Unity poza OneDrive (np. `C:\Dev\QuantumRoom`) i synchronizować go przez Git, a nie przez OneDrive.

> **Do poprawy w opisie:** w sekcji 4 wzór stanu jest pusty (`\[ \]`). Powinien brzmieć:
> |+⟩ = (|0⟩ + |1⟩) / √2

---

## 1. Architektura

Trzy warstwy, zależność tylko w dół:

```
┌─────────────────────────────────────────────┐
│ Prezentacja (Unity)                         │
│  QuantumTerminalUI, DoorController,         │
│  LightFlicker, AudioCues, PlayerController  │
└───────────────▲─────────────────────────────┘
                │ zdarzenia (C# events / UnityEvent)
┌───────────────┴─────────────────────────────┐
│ Logika gry                                  │
│  ExperimentController, ExperimentDefinition │
│  (ScriptableObject), DoorCondition          │
└───────────────▲─────────────────────────────┘
                │ wywołania
┌───────────────┴─────────────────────────────┐
│ Rdzeń kwantowy (czysty C#)                  │
│  Complex, QubitState / StateVector,         │
│  Gate (X, H, …), Circuit, Measurement       │
└─────────────────────────────────────────────┘
```

### Kluczowa zasada naukowa w kodzie
Wynik pomiaru **nie jest** `Random.value < 0.5f` zaszytym w przycisku. Kubit jest reprezentowany jako wektor amplitud zespolonych (α, β), a pomiar:
1. liczy prawdopodobieństwa z reguły Borna: P(0)=|α|², P(1)=|β|²,
2. losuje wynik zgodnie z nimi,
3. **kolapsuje stan** do |0⟩ lub |1⟩.

Konsekwencja, którą warto pokazać graczowi: ponowny pomiar bez ponownego przygotowania daje ten sam wynik. „Ponów eksperyment” = przygotuj stan od nowa (|0⟩ → H → |+⟩), a nie „losuj jeszcze raz”. To dokładnie realizuje „ważne założenie naukowe” z opisu i od razu przygotowuje grunt pod bramki.

---

## 2. Struktura projektu

```
Assets/
  _Project/
    Scripts/
      Quantum/          # rdzeń – osobny assembly (QuantumRoom.Quantum.asmdef), brak referencji do UnityEngine poza Random/Mathf
        Complex.cs
        StateVector.cs
        Gates.cs
        Circuit.cs
        Measurement.cs
        IRandomSource.cs
      Gameplay/
        ExperimentDefinition.cs   # ScriptableObject
        ExperimentController.cs
        DoorController.cs
        DoorCondition.cs
        GameFlow.cs
      Player/
        FirstPersonController.cs
        PlayerInteractor.cs
        IInteractable.cs
      UI/
        QuantumTerminalUI.cs
        TypewriterText.cs
        ProbabilityBars.cs
      Atmosphere/
        LightFlicker.cs
        AudioCueManager.cs
    Tests/
      EditMode/QuantumCoreTests.cs  # osobny asmdef testowy
    Data/Experiments/Exp01_Superposition.asset
    Scenes/Lab01.unity
    Art/  Audio/  Materials/  Prefabs/  Fonts/
```

---

## 3. Etapy realizacji (prototyp)

Każdy etap kończy się czymś, co da się uruchomić i sprawdzić.

### Etap 1 – Setup projektu (≈ 0,5 dnia)
- Projekt Unity 6 URP 3D, Input System, TextMeshPro (import TMP Essentials).
- Git + `.gitignore` (szablon Unity) + `.gitattributes` z LFS dla `*.fbx, *.png, *.wav, *.psd`.
- Struktura folderów jak wyżej, assembly definitions.
- Scena `Lab01` z płaszczyzną i światłem.

**Gotowe gdy:** projekt otwiera się czysto, pierwszy commit w repo.

### Etap 2 – Rdzeń kwantowy + testy (≈ 1 dzień)
- `Complex` (lub `System.Numerics.Complex` – dostępne w Unity przy .NET Standard 2.1).
- `StateVector` – na razie 1 kubit (2 amplitudy), ale API przygotowane na N kubitów (tablica 2ⁿ amplitud).
- `Gates`: `X`, `H` jako macierze 2×2; metoda `Apply(gate, qubitIndex)`.
- `Measurement.Measure(state, rng) → int` z kolapsem.
- `IRandomSource` – wstrzykiwane losowanie (w testach deterministyczne ziarno).
- `Circuit` – lista kroków (bramki), `Prepare()` = start od |0…0⟩ i zastosowanie kroków.

**Testy EditMode:**
- `H|0⟩` → amplitudy (1/√2, 1/√2), P(0)=P(1)=0,5.
- `X|0⟩ = |1⟩`, `HH|0⟩ = |0⟩`.
- Po pomiarze stan jest bazowy; drugi pomiar zwraca ten sam wynik.
- Statystyka: 10 000 pomiarów |+⟩ → udział zer w przedziale 0,48–0,52.
- Normalizacja: Σ|amp|² = 1 po każdej operacji.

**Gotowe gdy:** wszystkie testy zielone w Test Runnerze.

### Etap 3 – Postać FPP i interakcja (≈ 1 dzień)
- `FirstPersonController`: chodzenie (WASD), mysz, `CharacterController`, grawitacja; bez skoku/biegu (klimat, mały pokój).
- `PlayerInteractor`: raycast z kamery (zasięg ~2 m), podpowiedź „[E] Użyj” na celowniku.
- `IInteractable` z `Interact()` i `GetPrompt()`.
- Stan gracza: `Exploring` / `UsingTerminal` (blokada ruchu, odblokowanie kursora).

**Gotowe gdy:** można chodzić po szarym boxie i „użyć” kostki-placeholdera.

### Etap 4 – Pokój laboratoryjny (blockout) (≈ 1 dzień)
- Blockout z ProBuilder: pokój ~5×6 m, biurko z komputerem kwantowym (obudowa „kriostatu” + 2–3 monitory), drzwi w ramie.
- Kolizje, granice, punkt startowy gracza (budzi się np. przy ścianie, tyłem do komputera – eksploracja).
- Wstępne oświetlenie: ciemne otoczenie, monitory jako źródła światła (emissive + point/area light).

**Gotowe gdy:** pokój ma czytelny układ, komputer i drzwi przyciągają wzrok.

### Etap 5 – Terminal komputera kwantowego (≈ 2 dni)
- World Space Canvas na głównym monitorze; przy interakcji kamera płynnie podjeżdża przed ekran (lerp do `ViewPoint`), kursor odblokowany, `Esc` = powrót.
- `QuantumTerminalUI` – stany ekranu (prosta maszyna stanów):
  1. **Boot** – efekt pisania: `EKSPERYMENT 01: SUPERPOZYCJA` / „Układ został przygotowany…”.
  2. **Ready** – zapis stanu `|ψ⟩ = (|0⟩ + |1⟩)/√2`, paski prawdopodobieństw P(0)=50%, P(1)=50%, krótki opis superpozycji, przycisk `[ WYKONAJ POMIAR ]`.
  3. **Measuring** – 1–2 s animacji (szum, migotanie, dźwięk) – buduje napięcie.
  4. **Result** – duża cyfra 0/1, zapis stanu po kolapsie (`|0⟩` lub `|1⟩`), paski 100%/0%, wyjaśnienie.
  5. **Retry** (po wyniku 1) – komunikat, przycisk `[ PRZYGOTUJ UKŁAD PONOWNIE ]` → stan wraca do |+⟩ (z krótką informacją, że to nowe przygotowanie, nie „ponowne losowanie”).
- Styl terminala: monospace (np. JetBrains Mono / IBM Plex Mono, licencja OFL), zielony/bursztynowy na czarnym, scanlines (shader lub nakładka), bloom z URP.
- Teksty w `ExperimentDefinition` (ScriptableObject), nie w kodzie – łatwa edycja i przyszła lokalizacja.

**Gotowe gdy:** cały cykl pomiar → wynik → (ponów) działa na ekranie, wynik pochodzi z rdzenia kwantowego.

### Etap 6 – Drzwi i przepływ gry (≈ 1 dzień)
- `ExperimentController` publikuje zdarzenie `OnMeasured(int result)`.
- `DoorCondition` (serializowalna): wymagany wynik (na start `0`). Później: zbiór wyników, sekwencja, rozkład.
- `DoorController`: stany `Locked / Unlocking / Open`, animacja (Animator lub tween), lampka statusu nad drzwiami (czerwona → zielona), dźwięk zamka.
- Reakcja na wynik 1: lampka mruga, zgrzyt, komunikat terminala – bez otwierania.
- `GameFlow`: po przejściu przez drzwi trigger końca prototypu (ekran „Eksperyment 01 zakończony” / ciemny korytarz).

**Gotowe gdy:** gra jest przechodzalna od początku do końca.

### Etap 7 – Klimat i oprawa (≈ 2 dni)
- `LightFlicker` – migające świetlówki (szum Perlina + rzadkie dłuższe zgaśnięcia).
- Post-processing URP: vignette, film grain, lekka aberracja, bloom, ekspozycja ciemna.
- Audio: hum wentylacji/kriostatu (loop), brzęczenie świetlówek (3D), dźwięki terminala (klawisze, beep), zamek drzwi, subtelny drone narastający w trakcie pomiaru. Źródła: freesound.org (CC0) lub własne.
- Jeden „niepokojący” moment bez jumpscare’a, np. po pierwszym wyniku 1 światło gaśnie na sekundę, a na pobocznym monitorze pojawia się linia logu innego „uczestnika”.
- Podmiana blockoutu na proste modele/materiały (asset store: darmowe sci-fi lab props lub własne w Blenderze).

**Gotowe gdy:** gra wygląda i brzmi spójnie, nie jak szary box.

### Etap 8 – Szlif, testy, build (≈ 1 dzień)
- Menu główne (Start / Wyjście), pauza, ustawienia czułości myszy i głośności.
- Testy z 2–3 osobami: czy rozumieją, czym jest superpozycja po rozgrywce? (2 pytania kontrolne po grze).
- Build Windows, sprawdzenie wydajności.

**Łącznie prototyp: ok. 9–10 dni roboczych** dla jednej osoby znającej podstawy Unity.

---

## 4. Szkic kluczowego kodu rdzenia

```csharp
// Quantum/StateVector.cs
public sealed class StateVector {
    public int QubitCount { get; }
    readonly Complex[] amp;                 // długość 2^n

    public StateVector(int qubits) {
        QubitCount = qubits;
        amp = new Complex[1 << qubits];
        amp[0] = Complex.One;               // |0...0>
    }

    public double Probability(int basisIndex) => amp[basisIndex].Magnitude * amp[basisIndex].Magnitude;

    public void Apply(Gate2x2 g, int q) { /* pary amplitud różniące się bitem q */ }

    public int Measure(IRandomSource rng) {
        double r = rng.NextDouble(), acc = 0;
        for (int i = 0; i < amp.Length; i++) {
            acc += Probability(i);
            if (r < acc) { Collapse(i); return i; }
        }
        Collapse(amp.Length - 1); return amp.Length - 1;
    }

    void Collapse(int i) { Array.Clear(amp, 0, amp.Length); amp[i] = Complex.One; }
}
```

```csharp
// Gameplay/ExperimentDefinition.cs
[CreateAssetMenu(menuName = "QuantumRoom/Experiment")]
public class ExperimentDefinition : ScriptableObject {
    public string title;                  // "EKSPERYMENT 01: SUPERPOZYCJA"
    [TextArea] public string intro;
    [TextArea] public string explanation;
    public GateStep[] preparedCircuit;    // prototyp: [H na kubicie 0]
    public bool playerCanEditCircuit;     // prototyp: false
    public DoorCondition doorCondition;   // prototyp: wynik == 0
}
```

Dzięki temu Eksperyment 01 to po prostu obwód `[H]` przygotowany przez grę, a kolejne eksperymenty to te same dane z `playerCanEditCircuit = true`.

---

## 5. Rozwój po prototypie (sekcja 5 opisu)

| Wersja | Zawartość | Nowe elementy techniczne |
|---|---|---|
| **v0.2 – Bramka X** | Drzwi wymagają wyniku 1; gracz dodaje X do |0⟩. Pierwsze „deterministyczne” zadanie. | Edytor obwodu: oś czasu kubitu, paleta bramek (drag & drop w UI), podgląd stanu po każdym kroku |
| **v0.3 – H i interferencja** | Zagadka `H → H` daje zawsze 0 – gracz odkrywa, że superpozycja to nie „ukryty los”. | Wizualizacja amplitud (ze znakiem), opcjonalnie sfera Blocha |
| **v0.4 – Statystyka** | Drzwi wymagają rozkładu (np. „ok. 50/50 w 20 pomiarach”). | Tryb „shots” – histogram wyników |
| **v0.5 – Bramka Z / fazy** | `H Z H = X` – zagadka o fazie. | Fazy zespolone w UI |
| **v0.6 – 2 kubity** | CNOT, splątanie: dwoje drzwi otwiera się zawsze razem (00 lub 11). | `StateVector` dla n=2 (już przygotowany), bramki dwukubitowe |
| **v1.0** | 4–6 pokoi, fabuła odkrywana z logów, zakończenie. | System zapisu, ładowanie scen addytywnie |

Zasada z sekcji 8 opisu: każda nowa zagadka musi wynikać z realnej własności układu kwantowego, a jej rozwiązanie ma uczyć jednej konkretnej idei.

---

## 6. Ryzyka i jak ich uniknąć

| Ryzyko | Działanie |
|---|---|
| Rozrost zakresu (od razu edytor obwodów) | Prototyp = tylko sekcja 7. Edytor dopiero w v0.2. |
| Uproszczenia fizyczne wprowadzające w błąd | Rdzeń na amplitudach + testy; teksty edukacyjne sprawdzić z osobą znającą fizykę. |
| Gracz klika „pomiar” bez zrozumienia | Pokazywać zapis stanu i paski prawdopodobieństw przed i po pomiarze; krótkie wyjaśnienie wyniku. |
| Wynik 1 frustruje (losowe blokowanie) | Szybkie ponowienie + narracyjny komentarz; ewentualnie po 3 nieudanych próbach komputer sam „zauważa” wzór i daje wskazówkę o przyszłych bramkach. |
| Problemy z OneDrive i Unity | Projekt poza OneDrive, synchronizacja przez Git. |
| Horror przytłacza edukację | Napięcie z atmosfery i komunikatów, terminal zawsze czytelny i jasny. |

---

## 7. Checklista prototypu (sekcja 7 opisu)

- [x] jeden pokój laboratoryjny
- [x] sterowanie FPP
- [x] podejście do komputera i interakcja
- [x] ekran z opisem superpozycji
- [x] kubit w stanie |+⟩ (z rdzenia kwantowego, nie zaszyty los)
- [x] przycisk pomiaru, wynik 0 albo 1
- [x] proste wyjaśnienie wyniku
- [x] drzwi reagujące na wynik (0 = otwarte, 1 = reakcja + ponowienie)
