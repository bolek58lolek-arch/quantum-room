Projekt gry: Quantum Room
1. Opis gry
Quantum Room to krótki horror edukacyjny 3D z perspektywy pierwszej
osoby, tworzony w Unity. Gracz znajduje się w odizolowanym pokoju
badawczym, w którym jedynym sposobem na odblokowanie wyjścia jest
obsługa komputera kwantowego.

Gra łączy atmosferę tajemniczego laboratorium z nauką podstaw mechaniki
kwantowej. W kolejnych etapach rozwoju gracz będzie nie tylko obserwować
superpozycję stanów, ale także budować obwody kwantowe z bramek, aby
wpływać na wyniki pomiarów i otwierać kolejne drzwi.
2. Fabuła i punkt wyjścia
Gracz budzi się w niewielkim, opuszczonym pokoju laboratoryjnym. Nie zna
celu eksperymentu ani sposobu, w jaki się tam znalazł. W pomieszczeniu
znajdują się komputer kwantowy, kilka monitorów oraz zamknięte drzwi.

Na głównym ekranie komputera pojawia się komunikat:
EKSPERYMENT 01: SUPERPOZYCJA
Układ został przygotowany. Wykonaj pomiar, aby poznać jego wynik.

Komputer staje się głównym narzędziem gracza. Z czasem odkrywa on, że
kolejne zabezpieczenia laboratorium są powiązane z eksperymentami
kwantowymi.
3. Główna pętla rozgrywki
1. Eksploracja pokoju -- gracz rozgląda się, poznaje pomieszczenie
   i znajduje komputer kwantowy.
2. Odczytanie zadania -- komputer wyświetla krótkie wyjaśnienie
   aktualnego eksperymentu.
3. Przeprowadzenie eksperymentu -- gracz uruchamia przygotowany
   układ i wykonuje pomiar.
4. Interpretacja wyniku -- komputer pokazuje otrzymany wynik oraz
   jego znaczenie.
5. Odblokowanie drzwi -- wynik eksperymentu uruchamia mechanizm
   drzwi.
6. Przejście dalej -- po otwarciu drzwi gracz może przejść do
   następnego etapu historii.
4. Pierwszy etap gry: superpozycja stanów
Pierwsza wersja gry skupia się na jednym prostym eksperymencie. Na
komputerze znajduje się pojedynczy kubit przygotowany w superpozycji
dwóch stanów:
\[

\]
Ekran komputera pokazuje, że układ jest w superpozycji stanów
(|0`\rangle`{=tex}) i (|1`\rangle`{=tex}). Gracz może nacisnąć
przycisk „Wykonaj pomiar".

Po pomiarze komputer wyświetla jeden z dwóch wyników:
- 0 -- odpowiada stanowi (|0`\rangle`{=tex}),
- 1 -- odpowiada stanowi (|1`\rangle`{=tex}).
W tym przykładzie oba wyniki mają prawdopodobieństwo 50%. Wynik pomiaru
zostaje wykorzystany przez grę do odblokowania drzwi. Dla pierwszego
prototypu można przyjąć, że wynik 0 otwiera drzwi, a wynik 1 uruchamia
inną reakcję komputera i pozwala ponowić eksperyment po krótkim
komunikacie.
Ważne założenie naukowe
Superpozycja nie oznacza jedynie, że komputer ukrywa wcześniej
wylosowany wynik. Przed pomiarem stan kubitu opisuje kombinacja stanów
bazowych. Pomiar daje konkretny wynik z prawdopodobieństwem wynikającym
ze stanu układu.

W grze warto pokazywać zarówno zapis stanu, jak i prawdopodobieństwa
wyników. Dzięki temu gracz uczy się nie tylko obsługi przycisku, ale też
tego, co oznacza superpozycja.
5. Docelowy rozwój: budowanie obwodów kwantowych
W kolejnych wersjach komputer kwantowy zostanie rozbudowany o edytor
obwodów. Gracz będzie mógł dodawać bramki kwantowe do osi czasu kubitu,
a następnie uruchamiać obwód i wykonywać pomiar.

Planowane elementy:
- Bramka X -- zmienia stan bazowy (|0`\rangle`{=tex}) na
  (|1`\rangle`{=tex}) i odwrotnie.
- Bramka H (Hadamarda) -- pozwala przygotować lub przekształcić
  superpozycję stanów bazowych.
- Pomiar -- zamienia wynik kwantowy na klasyczny wynik 0 albo 1.
- Warunki otwierania drzwi -- konkretne drzwi reagują na określony
  wynik lub zestaw wyników eksperymentu.
Przykładowo, jedne drzwi mogą wymagać wyniku 0, a inne wyniku 1. W
dalszej części gry gracz będzie musiał samodzielnie ułożyć obwód, który
daje wymagany rozkład prawdopodobieństwa lub odpowiedni wynik pomiaru.
6. Klimat i oprawa
- Perspektywa pierwszej osoby (FPP).
- Małe, zamknięte pomieszczenia laboratoryjne.
- Ciemne oświetlenie, migające lampy i światło emitowane przez
  monitory.
- Oszczędne, niepokojące efekty dźwiękowe.
- Interfejs komputera kwantowego w stylistyce technicznego terminala.
- Napięcie budowane atmosferą, komunikatami i stopniowym odkrywaniem
  historii, a nie ciągłymi jumpscare'ami.
7. Zakres pierwszego prototypu
Pierwszy prototyp powinien być mały i możliwy do ukończenia. Ma
zawierać:
- jeden pokój laboratoryjny,
- sterowanie postacią z perspektywy pierwszej osoby,
- możliwość podejścia do komputera i wejścia z nim w interakcję,
- ekran komputera z opisem superpozycji,
- jeden przygotowany kubit w stanie (|+`\rangle`{=tex}),
- przycisk wykonania pomiaru i wynik 0 albo 1,
- proste wyjaśnienie wyniku,
- jedne drzwi reagujące na wynik eksperymentu.
Na tym etapie gracz nie buduje jeszcze własnego obwodu. Obwód jest
przygotowany przez grę. Edytor obwodów i bramki kwantowe zostaną dodane
w kolejnych etapach.
8. Kierunek projektu
Najważniejszym założeniem Quantum Room jest połączenie mechaniki gry
z rzeczywistymi zasadami obliczeń kwantowych. Każda nowa mechanika
powinna mieć sens edukacyjny i wynikać z działania układu kwantowego.

Docelowo komputer kwantowy stanie się główną mechaniką gry: gracz będzie
projektować obwody, wykonywać pomiary i wykorzystywać ich wyniki do
rozwiązywania zagadek oraz otwierania kolejnych drzwi.