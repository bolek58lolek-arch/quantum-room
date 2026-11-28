# Quantum Room

Edukacyjny horror FPP w Unity 6 (6000.0.35f1, URP). Opis gry i plan: `opisgry.md` i `PLAN_IMPLEMENTACJI.md` (folder OneDrive „superpozycje”).

## Struktura

- `Assets/_Project/Scripts/Quantum/` – rdzeń kwantowy (czysty C#, bez zależności od UnityEngine)
  - `StateVector` – wektor amplitud n kubitów, bramki, pomiar z kolapsem (reguła Borna)
  - `Gate` / `Gates` – bramki I, X, Z, H (walidacja unitarności)
  - `Circuit` – sekwencja bramek, `Prepare()` i `PrepareWithHistory()`
  - `DiracFormatter` – zapis stanu do terminala, np. `0.707|0⟩ + 0.707|1⟩`
  - `IRandomSource` – wstrzykiwane losowanie (deterministyczne testy)
- `Assets/_Project/Tests/EditMode/` – testy NUnit rdzenia
- Pozostałe foldery (`Gameplay`, `Player`, `UI`, `Atmosphere`, …) – kolejne etapy planu

## Konwencja kubitów

Kubit q = bit q indeksu bazy (jak w Qiskit). W etykietach najstarszy kubit po lewej: `|10⟩` = q1=1, q0=0.

## Testy

Unity: `Window > General > Test Runner > EditMode > Run All`.
