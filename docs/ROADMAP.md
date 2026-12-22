# Roadmapa projektu

**Tu sprawdzasz, na jakim etapie jesteśmy.** Szczegóły techniczne są w [docs/analiza](analiza/README.md).

## Teraz

**Etap 1: Unity, szkielet i ruch kończyn.** Plansze P1 i P9 działają w edytorze (testy i przejście symulowanym padem).

**Następny krok:** właściciel ocenia ruch z padem w ręku: czy sprawia frajdę i czy czuć ciężar. Scena: `Assets/Scenes/TestBoards.unity`.
Od tej oceny zależy, czy zostajemy przy obecnej architekturze.

## Etapy

| # | Etap | Status |
|---|---|---|
| 0 | Research i model fizyki | ✅ |
| 1 | Unity, szkielet i ruch kończyn | 🔵 |
| 2 | Siły i stabilność | ⚪ |
| 3 | Zmęczenie, tempo i upadek | ⚪ |
| 4 | Wyścig na podzielonym ekranie | ⚪ |
| 5 | Odczucia i trasy | ⚪ |
| 6 | Grafika | ⚪ |

⚪ nie zaczęty · 🔵 w toku · ✅ gotowy

Etap jest gotowy, gdy spełnia warunek „Gotowe, gdy". Etapy 1–5 ocenia właściciel projektu z padem w ręku.
Plansze P1–P11 opisuje [dokument 04](analiza/04-plansze-testowe-i-szkielet.md).

### 0. Research i model fizyki

- [x] Jak działa Cairn i porównanie z New Heights ([01](analiza/01-cairn-fizyka-wspinaczki.md))
- [x] Projekt naszej fizyki i sterowania ([02](analiza/02-fizyka-w-naszej-grze.md))
- [x] Pomiary prawdziwych wspinaczy ([03](analiza/03-biomechanika.md))
- [x] Szkielet i plansze testowe ([04](analiza/04-plansze-testowe-i-szkielet.md))
- [x] Modele sił, zmęczenia i plansz w Pythonie (`analiza/modele/`)
- [x] Właściciel potwierdza koniec researchu (2026-12-21)

**Gotowe, gdy:** właściciel to potwierdzi.

### 1. Unity, szkielet i ruch kończyn

- [x] Instalacja Unity i utworzenie projektu
- [x] Szkielet z kapsuł o wymiarach z dokumentu 04
- [x] Jeden pad: wybór kończyny, celowanie, chwyt
- [x] Port `effort_solver.py` na C# z tymi samymi testami (przeniesiony z etapu 2, bo na nim opiera się wybór bioder)
- [x] Mózg 1: biodra i IK
- [x] Podgląd do strojenia: strzałki sił, środek ciężkości, kolor jakości chwytu, suwaki
- [x] Plansza P1 (klamy w pionie) i P9 (daleki chwyt)
- [ ] Ocena właściciela na padzie

**Gotowe, gdy:** samo ruszanie kończynami sprawia frajdę i czuć ciężar ciała. Jeśli postać „lewituje",
wracamy do wyboru architektury (dokument 02, sekcja 2), zanim powstanie reszta.

### 2. Siły i stabilność

- [ ] Plansze P3, P4, P10, P11

**Gotowe, gdy:** testy C# dają wyniki modelu, a gracz bez tłumaczenia widzi, czemu pozycja jest zła.

### 3. Zmęczenie, tempo i upadek

- [ ] Port `fatigue_model.py`, drżenie, strzepywanie rąk
- [ ] Zabezpieczenia przed spamowaniem ruchów
- [ ] Ragdoll i lina, która zatrzymuje spadającego gracza
- [ ] Plansze P2, P5, P6, P7, P8

**Gotowe, gdy:** wszystkie plansze zachowują się jak w dokumencie 04, a upadek wydaje się sprawiedliwy.

### 4. Wyścig na podzielonym ekranie

- [ ] Drugi gracz i pad, dwie kamery, dwie identyczne ścianki
- [ ] Start, meta, wynik, rewanż

**Gotowe, gdy:** dwie osoby rozgrywają cały wyścig i chcą rewanżu.

### 5. Odczucia i trasy

- [ ] Oddech, dźwięki chwytów, wibracje, palce
- [ ] Magnezja (na start 3 użycia)
- [ ] Długość ścianki, liczba rund, więcej tras

**Gotowe, gdy:** stan postaci da się odczytać bez pasków i liczb.

### 6. Grafika

- [ ] Realistyczna postać na tym samym układzie kości
- [ ] Siłownia, oświetlenie, menu

**Gotowe, gdy:** gra wygląda na skończoną, a fizyka działa tak samo jak przed zmianą grafiki.

## Decyzje właściciela

| Data | Decyzja |
|---|---|
| 2026-12-21 | Każdy gracz ma swoją identyczną ściankę i ekran. Gracze sobie nie przeszkadzają. |
| 2026-12-21 | Postać jest realistyczna. Grafikę robimy na końcu. |
| 2026-12-21 | Zaczynamy od plansz z chwytami i szkieletu, żeby skupić się na fizyce. |
| 2026-12-21 | Unity instalujemy po zakończeniu researchu. |
| 2026-12-21 | Research zamknięty, zaczynamy pracę z Unity. Zmiany można wrzucać na `main`. |
| 2026-12-21 | Po odpadnięciu gracza zatrzymuje lina. |
| 2026-12-21 | Magnezja: na start 3 użycia. Szczegóły później. |
| 2026-12-21 | Długość ścianki i liczba rund: odłożone. |
| 2026-12-22 | Port solvera sił przeniesiony z etapu 2 do etapu 1. |

## Jak aktualizować

- Zadanie skończone: zaznacz je w tym samym commicie co pracę.
- Zmiana etapu: popraw sekcję „Teraz", tabelę i linię „Etap" w `CLAUDE.md`. Etap zamyka właściciel, nie agent.
- Nowa decyzja właściciela: dopisz wiersz z datą i popraw dokument, którego dotyczy.
