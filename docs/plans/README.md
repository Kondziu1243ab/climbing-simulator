# Plany pracy

Każdy podpunkt [roadmapy](../ROADMAP.md) ma tu swój plan. Roadmapa mówi **co i w jakiej kolejności** oraz co jest zrobione.
Plan mówi **jak**: pliki, kroki, testy i liczby. Analizy (`docs/analiza/`) mówią **dlaczego**, a [dokumentacja techniczna](../development/README.md),
jak działa dzisiejszy kod.

| Katalog | Etap |
|---|---|
| [etap-2](etap-2/) | Siły i stabilność |
| [etap-3](etap-3/) | Zmęczenie, tempo i upadek |
| [etap-4](etap-4/) | Chwyty (robimy przed etapem 3) |
| [etap-5](etap-5/) | Grafika |
| [etap-6](etap-6/) | Odczucia, ściany i menu |
| [etap-7](etap-7/) | Drugi gracz i wyścig |
| [etap-8](etap-8/) | Faza 2: trasy techniczne |

## Jak pracujemy nad podpunktem

1. **Wybierz** pierwszy niezrobiony podpunkt z roadmapy, którego zależności są zamknięte.
2. **Odśwież plan.** Porównaj „Co już wiemy" z kodem i zmierz ponownie to, co mogło się zmienić. Plan w stanie *szkic*
   doprowadź do stanu *gotowy*, zanim powstanie kod. Pytania do właściciela zadaj teraz, nie w połowie pracy.
3. **Załaduj skille:** `climbing-physics` i to, co plan wymienia z `unity:using-unity`.
4. **Zmienia się wzór?** Najpierw Python (`docs/analiza/modele/`, wszystkie trzy skrypty), potem C#.
5. **Najpierw test z liczbą** z sekcji „Testy", potem kod. Test musi umieć się nie udać: popsuj kod na próbę i sprawdź.
6. **Sprawdź w edytorze** (niżej). Nie piszemy, że coś działa, jeśli tego nie zmierzono.
7. **Zamknij jednym commitem:** kod, testy, odhaczony plan z sekcją „Wynik", roadmapa i poprawione dokumenty. Naprawiony błąd fizyki trafia
   też do [dziennika poprawek](../development/physics/dziennik-poprawek.md).

**Gdy pomiar przeczy planowi, zmieniamy plan** i zapisujemy dlaczego. Zmiana, która dotyka innego podpunktu, trafia też do jego planu.

## Stany planu

- **szkic:** kierunek jest jasny, szczegóły zależą od wcześniejszych wyników. Nie zaczynamy kodu.
- **gotowy:** można zacząć pracę.
- **zamknięty:** zrobione, sekcja „Wynik" zawiera datę i liczby.

Etapy 5–8 to w większości szkice, celowo. Ich szczegóły zależą od tego, co wyjdzie wcześniej.

## Najpierw jeden gracz

Do końca etapu 6 budujemy i testujemy grę dla jednej osoby. Wszystko, co dotyczy drugiego gracza, trafia do etapu 7.
Żeby dało się go później dodać bez przebudowy, od początku pilnujemy dwóch rzeczy: stan wspinacza należy do obiektu, a nie do zmiennych
globalnych, i symulacja nie zawiera losowości.

## Stałe sprawdziany

Przy każdej zmianie w `Assets/Scripts/Core`:

| Co | Warunek |
|---|---|
| Testy EditMode | wszystkie przechodzą |
| Miara lewitacji na P1 ([poza i ruch](../development/physics/poza-i-ruch.md#jak-ciało-tam-idzie)) | RMS poniżej 0,05 BW |
| Spokojne ciało na czterech chwytach | nie porusza się, w pionie i w 30° |
| Losowe wejście | żadnej popsutej pozy, żadnej zablokowanej kończyny |
| Tabela plansz (`BoardTests`) | nic się nie pogorszyło względem poprzedniego commita |
| Koszt kroku | średnio poniżej 1 ms na gracza w edytorze (2026-12-23: 0,59 ms, 99% poniżej 1,4 ms) |

Przy zmianie w scenie, sterowaniu lub widoku dodatkowo: Play Mode przejechany wirtualnym padem albo klawiaturą, zero błędów
w konsoli i obejrzane klatki z ruchu, nie tylko z postoju.

```
python docs/analiza/modele/effort_solver.py
python docs/analiza/modele/fatigue_model.py
python docs/analiza/modele/test_boards.py
unity command script recompile
unity command test run --mode editor --filter-type assembly --filter ClimbingSim.Core.Tests
```

## Nowy plan

Skopiuj [szablon](szablon.md). Numer to etap i kolejny podpunkt, np. `2.10`. Dopisz go w roadmapie w tym samym commicie.
Przeniesiony plan dostaje nowy numer, a stary zostaje pusty, żeby pozostałe się nie przesuwały (tak zniknął 3.3).
Wyjątek: 2026-12-22 etapy 5 i 6 zamieniły się miejscami i dostały nowe numery. W starszych commitach 5.x to odczucia, a 6.x grafika.
Plan ma mieścić się na jednym ekranie lub dwóch. Jeśli jest dłuższy, to są dwa podpunkty.
