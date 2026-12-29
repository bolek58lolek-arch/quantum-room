# Quantum Room

Edukacyjny horror FPP w Unity 6 (6000.0.35f1, URP) o obliczeniach kwantowych. Każde drzwi otwiera poprawnie zbudowany obwód kwantowy – fizyka liczona naprawdę. Opis gry i plan: `opisgry.md` i `PLAN_IMPLEMENTACJI.md` (folder OneDrive „superpozycje”).

## Szybki start

1. Otwórz projekt w Unity Hub.
2. **Quantum Room → Zbuduj wszystko (menu + komory)**.
3. Play w scenie `MainMenu`.

Build: **Quantum Room → Zbuduj grę (Windows)** → `Builds/Windows/QuantumRoom.exe`.

## Komory

| Scena | Eksperyment | Idea |
|---|---|---|
| Lab01 | Superpozycja | pomiar daje losowy wynik i niszczy superpozycję |
| Lab02 | Bramka X | tablica: macierz × kolumna amplitud i 3 zadania rachunkowe (odblokowują pomiar); pewność (X) kontra szczęście (H): 1 × 3 |
| Lab03 | Interferencja | tablica: macierz H i 3 zadania rachunkowe (odblokowują pomiar); H·H = pewne 0; pomiar w środku niszczy interferencję |
| Lab04 | Rozkład | seria 60 pomiarów, bramka R (obrót 60°), histogram |
| Lab05 | Faza | H [ … ] H – Z zmienia tylko znak amplitudy, a H·Z·H = X |
| Lab06 | Splątanie | 2 kubity: H + CX → \|Φ+⟩; wyniki losowe, ale zawsze zgodne |
| Lab07 | Orakulum (finał) | algorytm Deutscha: stała czy zbalansowana f jednym zapytaniem |

Nowa komora = wpis w `Assets/_Project/Editor/LabConfigs.cs` (+ teksty w assecie eksperymentu).

## Struktura

- `Scripts/Quantum/` – rdzeń kwantowy (czysty C#): `StateVector`, `Gate`/`Gates` (I, X, Z, H, R, Ry), `Circuit` (bramki kontrolowane CX, orakulum Uf, pomiary pośrednie, `BranchHistory`), `Concurrence` (miara splątania), `Statistics`, `DiracFormatter`
- `Scripts/Gameplay/` – `ExperimentDefinition` (ScriptableObject), `ExperimentController`, drzwi, interakcje
- `Scripts/UI/` – terminale (`QuantumTerminalUI`, `CircuitTerminalUI`), menu, pauza, ustawienia
- `Scripts/Player/`, `Scripts/Atmosphere/`, `Scripts/Core/` – sterowanie FPP, klimat, ustawienia i sceny
- `Editor/` – budowniczowie scen i buildu
- `Tests/EditMode/` – testy rdzenia (Window → General → Test Runner)
- `Tools/generate_audio.py` – proceduralne dźwięki (placeholdery)

## Konwencja kubitów

Kubit q = bit q indeksu bazy (jak w Qiskit). W etykietach najstarszy kubit po lewej: `|10⟩` = q1=1, q0=0.
