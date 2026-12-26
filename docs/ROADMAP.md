# Roadmapa projektu

**Tu sprawdzasz, na jakim etapie jesteśmy.** Każdy podpunkt ma szczegółowy plan w [docs/plans](plans/README.md), a uzasadnienia
są w [docs/analiza](analiza/README.md).

## Teraz

**Etap 3: zmęczenie, tempo i upadek.** Chwyty (4.1–4.6) są skończone. Z dużych ścian pierwsza testowa, Sprint, już stoi (4.7), druga powstanie po 3.8, a docelowe (4.8) po 9.1. Z etapu 2 zostały 2.8 i 2.9 (test na padzie).

**Główny tryb** (decyzja właściciela z 2026-12-22): pionowa ściana na czas, jak na zawodach. Zawodnik pnie się prosto w górę, a zegar zatrzymuje
dotknięcie ostatniego elementu. Wygrywa najlepszy czas, a jedno przejście trwa 2–5 minut. Trasy techniczne, nie na szybkość, to faza 2 (etap 8).

**Kolejność** (decyzje właściciela z 2026-12-23 i 2026-12-24):

1. ✅ **Chwyty** grupa po grupie (4.2–4.5) i mały refaktor pod nowe ściany i gracza, który się myli (4.6).
2. **Zmęczenie, potknięcie, upadek, skok i lina** na prowizorycznej ścianie prób (3.10, potem 3.1–3.8). Skok (3.12) dołożony przed ragdollem, na prośbę właściciela.
3. **Dwie ściany testowe** według wizji agenta, bez researchu (4.7). Sprawdzamy na nich fizykę, mechaniki i grywalność, a po drodze dostrajamy fizykę.
4. **Pełne przejście i finalny test fizyki** na obu ścianach testowych, z błędami gracza (3.9, 3.11), i symulacje rywalizacji (9.1).
5. **Dwie docelowe ściany:** dopiero teraz research prawdziwych ścianek (4.8). Potem druga połowa **grywalności**: testy właściciela na padzie (9.2).
6. Grafika → dźwięk i menu → drugi gracz → faza 2.

Chwyty są przed zmęczeniem (decyzja z 2026-12-23): zmęczenie liczy się względem siły chwytu, a prawdziwe chwyty sprawdzą sylwetkę, zanim dojdzie reszta.

**Chwyty są skończone** (2026-12-24): 14 typów w sześciu grupach, każda oceniona przez właściciela. Refaktor 4.6 też: ściany są na liście, a jeden wirtualny
gracz umie się mylić. **Kończyny się męczą** (3.1), a prowizoryczna ściana prób (3.10) pokazuje to w niecałą minutę.
**Pośpiech kosztuje** na trudnych odcinkach (3.4), a na raz rusza się tylko jedna kończyna. **Po ciele widać**
zmęczenie, granicę siły i to, że zaraz się odpadnie (3.2, poprawione po ocenie właściciela: łokcie, odpoczynek tak szybki jak męczenie, widać podniesioną rękę).
**Postać odpada** (3.5): najpierw puszcza ta kończyna, która nie wytrzymała, chwilę później spada ciało, a gra podaje powód. Nagły błąd da się naprawić.
**Postać skacze** (3.12): trzymasz A, celujesz, puszczasz. Pewny skok to ok. 1 m, kolor chwytów mówi przed nim, czy się uda, a cena w siłach rąk pilnuje, żeby samo skakanie nie wygrywało.
**Pierwsza ściana testowa stoi** (4.7): [Sprint](plans/etap-4/4.7-dwie-sciany-testowe.md#wynik-ściany-sprint-2026-12-25), 25 m na dobrych chwytach, z przerwą na skok i rozwidleniem. Po pierwszej ocenie właściciela ([C19–C21](concerns/2026-12-25-pajak-na-sprincie.md)) ma nowy układ: postać stoi na prostszych nogach, kolano nie przeskakuje, a zgięte nogi męczą. Czeka na ocenę nowego filmu.
**Zła technika kosztuje** (3.13): pająk jest dozwolony i na dobrych chwytach nawet szybszy, ale spala nogi, a na trudnych chwytach kończy się upadkiem. Ratunek to wyprostować nogi. Czeka na ocenę filmu.
**Nogi są ludzkie** (3.14): biodro ma zakres jak u człowieka, kolana są spokojniejsze, a w kucaku miednica się cofa. Nogi pająka męczą się jak przedtem. Czeka na ocenę filmu.
**Ciało spada jak ciało** (3.6): po odpadnięciu przejmuje je fizyka Unity, z rozpędem i zginaniem stawów, bez przeskoku. Czeka na ocenę filmu.
**Lina łapie** (3.7): upadek nie kończy już biegu. Postać zawisa 1–2 m niżej i sama łapie ostatnie dobre chwyty, kończyna po kończynie. Gracz odzyskuje ją po 2,5 s, a zegar biegnie dalej. Czeka na ocenę nowego filmu.
**Całość jest dostrojona** (3.8): lina odkłada postać na chwyty, na których da się odpocząć, więc wszystkich ośmiu wirtualnych graczy z błędami dochodzi na ścianie prób do mety (przedtem pięciu). Skok i pośpiech nie wymagały zmian. Czeka na ocenę, czy upadki są sprawiedliwe.
**Następne:** druga ściana testowa, siła (4.7).

**Ścianki:** [opisy typów i szkice trzech ścian](climbing-wall-types/propozycja-scian.md) są gotowe jako materiał do 4.7 i 4.8. Pierwsza ściana to Sprint (szybka wspinaczka).

**Ściana 25 m jest teraz za trudna** na gładkim odcinku, ok. 10 m nad ziemią. Z ośmiu wirtualnych graczy bez błędów spada tam trzech, a z ośmiu z błędami do mety dochodzi jeden (2026-12-24).
Zostawiamy to do nowych ścian (4.7).

**Do grania i prób:** `Sprint` (pierwsza ściana testowa), `TrialWall` (krótka ściana prób) i `SpeedWall`, ściana 25 m, odliczanie, zegar, przycisk na szczycie i rekord.
Obok jest 16 plansz testowych i 14 typów chwytów, a wirtualny gracz przechodzi je i główną ścianę w testach.
Jak działa fizyka i co w niej naprawiliśmy: [docs/development](development/README.md).

**Dług:** nikt jeszcze nie grał na prawdziwym padzie. Pomiary mówią, że ciało porusza się siłą chwytów, ale nie mówią, czy to
sprawia frajdę. Do czasu zakupu pada można grać na klawiaturze (U I J K + WSAD).

## Etapy

| # | Etap | Status |
|---|---|---|
| 0 | Research i model fizyki | ✅ |
| 1 | Unity, szkielet i ruch kończyn | ✅ |
| 2 | Siły i stabilność | 🔵 |
| 4 | Chwyty i ściany (4.7 po 3.8, 4.8 po 9.1) | 🔵 |
| 3 | Zmęczenie, tempo i upadek | 🔵 |
| 9 | Grywalność (przed etapem 5) | ⚪ |
| 5 | Grafika | ⚪ |
| 6 | Odczucia, ściany i menu | ⚪ |
| 7 | Drugi gracz i wyścig | ⚪ |
| 8 | Faza 2: trasy techniczne | ⚪ |

⚪ nie zaczęty · 🔵 w toku · ✅ gotowy

Etap jest gotowy, gdy spełnia warunek „Gotowe, gdy". Etapy 1–4, 6, 7 i 9 ocenia właściciel projektu z padem w ręku, a etap 5 na obrazie z gry.
Podpunkty robimy w kolejności z tej strony, chyba że plan mówi inaczej w „Zależy od". Etapy 2–4 są zaplanowane do końca. Plany etapów 5–9
to w większości szkice, które uzupełniamy tuż przed rozpoczęciem.

**Do końca etapu 6 robimy grę dla jednego gracza.** Wszystko, co dotyczy drugiego, jest w etapie 7.

Plansze P1–P13 opisuje [dokument 04](analiza/04-plansze-testowe-i-szkielet.md).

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
- [x] Rewizja zgodności z dokumentacją i Cairn ([02](analiza/02-fizyka-w-naszej-grze.md), sekcja 3)
- [x] Pomiar ciężaru zamiast oceny na padzie (właściciel nie ma teraz pada)

**Gotowe, gdy:** samo ruszanie kończynami sprawia frajdę i czuć ciężar ciała. Jeśli postać „lewituje",
wracamy do wyboru architektury (dokument 02, sekcja 2), zanim powstanie reszta.

### 2. Siły i stabilność

- [x] [2.1](plans/etap-2/2.1-cialo-nadaza-za-modelem.md) Ciało nadąża za modelem na trudnych planszach
- [x] [2.2](plans/etap-2/2.2-chwyty-i-automat-plansz.md) Komplet chwytów i automat do plansz
- [x] [2.3](plans/etap-2/2.3-p4-zegar.md) P4 Zegar: orientacja chwytu decyduje
- [x] [2.4](plans/etap-2/2.4-p3-stopy-na-tarcie.md) P3 Klamy, a stopy na gładkiej ścianie
- [x] [2.5](plans/etap-2/2.5-p10-drzwi-od-stodoly.md) P10 Drzwi od stodoły, wolna kończyna i obrót bioder
- [x] [2.6](plans/etap-2/2.6-p11-komin-i-panele.md) P11 Komin: test solvera (ściana z kilku płaszczyzn przeszła do 8.3)
- [x] [2.11](plans/etap-2/2.11-porzadki-w-kodzie.md) Porządki w kodzie (przed 2.10)
- [x] [2.10](plans/etap-2/2.10-glowny-tryb.md) Główny tryb: ściana na czas (przed 2.7)
- [x] [2.7](plans/etap-2/2.7-widac-czemu-pozycja-jest-zla.md) Widać, czemu pozycja jest zła
- [x] [2.12](plans/etap-2/2.12-testy-i-tabela-chwytow.md) Porządki w testach i jedna tabela chwytów
- [x] [2.13](plans/etap-2/2.13-nogi-wypychaja-cialo.md) Nogi wypychają ciało (przed chwytami)
- [ ] [2.8](plans/etap-2/2.8-automatyczny-wybor-konczyny.md) Drugi tryb sterowania: automatyczny wybór kończyny
- [ ] [2.9](plans/etap-2/2.9-test-na-padzie.md) Pierwszy test na padzie

Podpunkt 2.9 czeka na pada (najlepiej zaraz po 3.7), a 2.8 może poczekać. Oba nie blokują etapów 3 i 4.

**Gotowe, gdy:** testy C# dają wyniki modelu, główny tryb da się przejść od startu do mety, a gracz bez tłumaczenia widzi, czemu pozycja jest zła.

### 4. Chwyty i ściany

- [x] [4.1](plans/etap-4/4.1-research-chwytow.md) Research: wszystkie chwyty siłowniane i zatwierdzona lista
- [x] [4.2](plans/etap-4/4.2-specyfikacja-i-model.md) Specyfikacja fizyczna i model w Pythonie
- [x] [4.3](plans/etap-4/4.3-chwyty-w-unity.md) Chwyty w Unity
- [x] [4.4](plans/etap-4/4.4-dlon-i-stopa-na-chwycie.md) Dłoń i stopa na chwycie
- [x] [4.5](plans/etap-4/4.5-poligon-chwytow.md) Poligon: laboratorium i próby każdego chwytu
- [x] [4.6](plans/etap-4/4.6-lista-scian-i-wirtualny-gracz.md) Refaktor: lista ścian i jeden wirtualny gracz
- [ ] 4.7 Dwie ściany testowe: robimy po 3.8, więc stoją na liście etapu 3
- [ ] 4.8 Dwie docelowe ściany: robimy po 9.1, więc stoją na liście etapu 9

Po zatwierdzeniu listy 4.2–4.4 robimy **grupa po grupie**, z nagraniem do oceny po każdej. Grupy 1–4 zrobione 2026-12-23, grupy 5 i 6 2026-12-24, [wyniki](plans/etap-4/4.5-poligon-chwytow.md#wyniki-grup).

**Gotowe, gdy:** każdy zatwierdzony chwyt ma kartę i zachowuje się zgodnie z nią w rękach postaci, a właściciel zaakceptował wygląd obu ścian.
Czy różnicę między chwytami czuć w ręku, sprawdzi pad.

### 3. Zmęczenie, tempo i upadek

- [x] [3.10](plans/etap-3/3.10-mala-plansza-prob.md) Prowizoryczna ściana do zmęczenia i upadków (na początek)
- [x] [3.1](plans/etap-3/3.1-zmeczenie.md) Zmęczenie kończyn
- [x] [3.2](plans/etap-3/3.2-drzenie.md) Drżenie i sygnały zmęczenia (przyjęte, znaczenie pulsowania ocenimy jeszcze raz w 3.8)
- [x] [3.4](plans/etap-3/3.4-tempo-i-zapas-laski.md) Tempo: świeży chwyt i zapas łaski
- [x] [3.5](plans/etap-3/3.5-odpadniecie.md) Odpadnięcie: trzyma, drży, puszcza, spada (czeka na ocenę powodów)
- [x] [3.12](plans/etap-3/3.12-skok.md) Skok: wybicie z chwytów, lot i złapanie (czeka na ocenę filmu)
- [x] [3.13](plans/etap-3/3.13-koszt-techniki.md) Koszt techniki: źle wolno, ale to męczy (research, siła mięśni, testy i film)
- [x] [3.14](plans/etap-3/3.14-ludzkie-nogi.md) Ludzkie nogi: zakres biodra, spokojne kolano, miednica cofnięta w kucaku
- [x] [3.6](plans/etap-3/3.6-ragdoll.md) Ragdoll przy upadku (czeka na ocenę filmu)
- [x] [3.7](plans/etap-3/3.7-lina-i-powrot.md) Lina: zatrzymanie i powrót na ścianę (czeka na ocenę filmu)
- [x] [3.8](plans/etap-3/3.8-plansze-trudne.md) Plansze w pionie i strojenie całości (czeka na ocenę upadków)
- [ ] [4.7](plans/etap-4/4.7-dwie-sciany-testowe.md) Dwie ściany testowe (z etapu 4): Sprint gotowy do oceny, druga po 3.8
- [ ] [3.9](plans/etap-3/3.9-pelne-przejscie-jednego-gracza.md) Pełne przejście dla jednego gracza
- [ ] [3.11](plans/etap-3/3.11-finalny-test-fizyki.md) Finalny test fizyki na dwóch ścianach

**Gotowe, gdy:** plansze w pionie zachowują się jak w dokumencie 04, upadek wydaje się sprawiedliwy, a jeden gracz może przejść
obie ściany od startu do mety w 2–5 minut.

### 9. Grywalność (przed etapem 5)

Połowa to symulacje, połowa testy właściciela.

- [ ] [9.1](plans/etap-9/9.1-symulacje-rywalizacji.md) Symulacje: czy wyścig jest ciekawy
- [ ] [4.8](plans/etap-4/4.8-dwie-docelowe-sciany.md) Dwie docelowe ściany: research, układ i ocena wyglądu (z etapu 4)
- [ ] [9.2](plans/etap-9/9.2-testy-wlasciciela.md) Testy właściciela na padzie

**Gotowe, gdy:** lepszy gracz zwykle wygrywa, błąd kosztuje, a właściciel sam z siebie próbuje poprawić swój czas.

### 5. Grafika

Zaraz po fizyce głównego trybu. Dźwięk, menu i nauka gry powstają już na docelowym obrazie.

- [ ] [5.1](plans/etap-5/5.1-kierunek-artystyczny.md) Kierunek artystyczny
- [ ] [5.2](plans/etap-5/5.2-wybor-postaci.md) Wybór modelu postaci
- [ ] [5.3](plans/etap-5/5.3-podpiecie-postaci.md) Podpięcie postaci do szkieletu
- [ ] [5.4](plans/etap-5/5.4-palce-glowa-i-zycie.md) Palce, głowa i życie w ciele
- [ ] [5.5](plans/etap-5/5.5-chwyty-i-scianka.md) Chwyty i ścianka
- [ ] [5.6](plans/etap-5/5.6-silownia-swiatlo-efekty.md) Siłownia, światło i efekty

**Gotowe, gdy:** główny tryb wygląda jak skończona gra, a fizyka działa tak samo jak przed zmianą grafiki.

### 6. Odczucia, ściany i menu

- [ ] [6.1](plans/etap-6/6.1-dzwiek.md) Dźwięk i oddech
- [ ] [6.2](plans/etap-6/6.2-wibracje.md) Wibracje
- [ ] [6.3](plans/etap-6/6.3-scianka-i-narzedzie-do-tras.md) Ścianka i narzędzie do układania tras
- [ ] [6.4](plans/etap-6/6.4-sciany-glownego-trybu.md) Ściany głównego trybu
- [ ] [6.5](plans/etap-6/6.5-menu-i-ustawienia.md) Menu i ustawienia
- [ ] [6.6](plans/etap-6/6.6-nauka-i-czytelnosc.md) Nauka gry i test „bez pasków i liczb"
- [ ] [6.7](plans/etap-6/6.7-wydajnosc-i-wersja-koncowa.md) Wydajność i skończona wersja dla jednego gracza

**Gotowe, gdy:** gra dla jednego gracza jest skończona, a stan postaci da się odczytać bez pasków i liczb.

### 7. Drugi gracz i wyścig

- [ ] [7.1](plans/etap-7/7.1-dwoch-graczy-i-pady.md) Dwóch graczy i dwa pady
- [ ] [7.2](plans/etap-7/7.2-podzielony-ekran.md) Podzielony ekran
- [ ] [7.3](plans/etap-7/7.3-rowne-szanse.md) Dwie identyczne ścianki i równe szanse
- [ ] [7.4](plans/etap-7/7.4-przebieg-wyscigu.md) Przebieg wyścigu: start, meta, wynik, rewanż
- [ ] [7.5](plans/etap-7/7.5-interfejs-wyscigu.md) Interfejs wyścigu
- [ ] [7.6](plans/etap-7/7.6-drugi-gracz-w-reszcie-gry.md) Drugi gracz w dźwięku, menu i grafice
- [ ] [7.7](plans/etap-7/7.7-test-we-dwoje.md) Test we dwoje

**Gotowe, gdy:** dwie osoby rozgrywają cały wyścig na podzielonym ekranie i chcą rewanżu.

### 8. Faza 2: trasy techniczne

Drugi tryb, w którym liczy się pomysł, a nie szybkość. Zaczynamy po skończeniu głównego trybu.

- [ ] [8.1](plans/etap-8/8.1-strzepywanie.md) Strzepywanie rąk i odpoczynek
- [ ] [8.2](plans/etap-8/8.2-przewieszenia.md) Przewieszenia: P5p, P6, P7, P8
- [ ] [8.3](plans/etap-8/8.3-sciana-z-kilku-plaszczyzn.md) Ściana z kilku płaszczyzn
- [ ] [8.4](plans/etap-8/8.4-magnezja.md) Magnezja
- [ ] [8.5](plans/etap-8/8.5-reszta-chwytow.md) Reszta chwytów
- [ ] [8.6](plans/etap-8/8.6-trasy-techniczne.md) Tryb techniczny i jego trasy

**Gotowe, gdy:** właściciel wraca do trasy, z której spadł, bo ma pomysł, jak przejść ją inaczej.

## Pytania czekające na właściciela

Żadne nie blokuje najbliższej pracy. Zadamy je ponownie, gdy podpunkt się zacznie.

| Pytanie | Nasza propozycja | Potrzebne przed |
|---|---|---|
| Czy zostają biodra pod gałką? | Rozstrzyga test na padzie. W symulacji nie pomagają, bo automat robi to sam | [2.9](plans/etap-2/2.9-test-na-padzie.md) |
| Dokąd cofa upadek? | Na ostatni dobry komplet chwytów, 1–2 m niżej | [3.7](plans/etap-3/3.7-lina-i-powrot.md) |
| Nazwa gry i firmy | – | [3.9](plans/etap-3/3.9-pelne-przejscie-jednego-gracza.md) |
| Która postać? | Darmowa: MetaHuman, a zapasowo Mixamo | [5.2](plans/etap-5/5.2-wybor-postaci.md) |
| Języki gry | – | [6.5](plans/etap-6/6.5-menu-i-ustawienia.md) |
| Najsłabszy komputer docelowy i plan wydania | – | [6.7](plans/etap-6/6.7-wydajnosc-i-wersja-koncowa.md) |
| Co po mecie pierwszego gracza i ile rund? | Drugi ma 10 s, gramy do dwóch zwycięstw | [7.4](plans/etap-7/7.4-przebieg-wyscigu.md) |
| Czy na trasach technicznych ma być komin? | Nie, chyba że trasa go potrzebuje | [8.3](plans/etap-8/8.3-sciana-z-kilku-plaszczyzn.md) |
| Magnezja: na liczbę chwytów czy na czas? | 8 chwytów, obie ręce naraz | [8.4](plans/etap-8/8.4-magnezja.md) |
| Co decyduje o wygranej w trybie technicznym? | Zaproponujemy zasady po głównym trybie | [8.6](plans/etap-8/8.6-trasy-techniczne.md) |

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
| 2026-12-22 | Nie ma teraz pada, więc opieramy się na symulacji. Weryfikację i zamknięcie etapu 1 właściciel zlecił agentowi. |
| 2026-12-22 | Każdy punkt roadmapy dzielimy na podpunkty, a każdy podpunkt ma szczegółowy plan w `docs/plans/`. |
| 2026-12-22 | Osobny etap dla chwytów: najpierw research i zapis, potem fizyka każdego chwytu i testy z postacią. |
| 2026-12-22 | Drugi gracz na samym końcu. Najpierw cała gra działa dla jednego. |
| 2026-12-22 | Stopę stawiamy tylko na oznaczonych polach i stopniach. Wracamy do tego przy trasach (6.4). |
| 2026-12-22 | Plansza P4 dostaje klamy między obróconymi krawądkami, żeby człowiek mógł ją przejść. |
| 2026-12-22 | Komin w etapie 2 tylko jako test solvera. Ściana z kilku płaszczyzn później (dziś 8.3). |
| 2026-12-22 | Główny i domyślny tryb: pionowa ściana na czas, jak na zawodach. Wygrywa najlepszy czas, zatrzymany dotknięciem ostatniego elementu. |
| 2026-12-22 | To przede wszystkim gra dla zabawy. Jedno przejście ma trwać 2–5 minut. |
| 2026-12-22 | Najpierw powstaje główny tryb (2.10). Trasy techniczne, przewieszenia, odpoczynek, magnezja i ściana z kilku płaszczyzn to faza 2. |
| 2026-12-22 | Grafika zaraz po fizyce głównego trybu. Zmienia to decyzję z 2026-12-21, że grafika jest na końcu. |
| 2026-12-22 | Etap 4 obejmuje tylko chwyty na pionową ścianę. Pełny katalog jest w fazie 2 (8.5). |
| 2026-12-22 | Refaktor przed dalszą pracą (2.11), bez zmiany zachowania gry. |
| 2026-12-22 | Ściana głównego trybu ma 25 m. |
| 2026-12-23 | Drżenie i sygnały kłopotu są w porządku. Do poprawy praca nóg: postać chodzi jak pająk (2.13). |
| 2026-12-23 | Chwyty przed zmęczeniem i upadkiem. Do gry wchodzą wszystkie chwyty siłowniane, a w fazie 2 zostają rysy, bryły i zahaczenia. Zmienia to decyzję z 2026-12-22 o samych chwytach na pionową ścianę. |
| 2026-12-23 | Finałem etapu 4 jest osobna ściana ze wszystkimi chwytami. Główna ściana zostaje bez zmian. |
| 2026-12-23 | Nagranie do oceny po każdej grupie chwytów. |
| 2026-12-23 | Lista chwytów zatwierdzona: 14 typów w 6 grupach, mocniejsza mała krawądka (0,45 → 0,6) i stopa na chwytach po ręce (4.1). |
| 2026-12-23 | Grupa 1 chwytów (klamy i krawądki) oceniona dobrze. |
| 2026-12-23 | Grupa 2 chwytów (boczny, odwrotny boczny, podchwyt) oceniona dobrze. |
| 2026-12-23 | Przy chwytach zostaje jeden schemat ruchów i układ plansz ([C12](concerns/2026-12-23-schemat-i-bledy-gracza.md)). |
| 2026-12-23 | Nowa kolejność: chwyty → dwie docelowe ściany → zmęczenie i upadek na małej planszy → finalny test fizyki → Grywalność → grafika. |
| 2026-12-23 | Dwie docelowe ściany zastępują osobną ścianę ze wszystkimi chwytami. Ściana 25 m zostaje do porównań. |
| 2026-12-23 | Grupa 3 chwytów (stopy) oceniona dobrze. |
| 2026-12-23 | Potknięcia i upadki przy szybkim tempie są częścią rywalizacji, więc wirtualny gracz ma umieć się mylić. |
| 2026-12-24 | Grupy 4 (oblaki), 5 (dziurki) i 6 (ściskacze) chwytów ocenione dobrze. |
| 2026-12-24 | Zmęczenie, potknięcia i upadki przed dwiema docelowymi ścianami, na prowizorycznej ścianie skrojonej pod te mechaniki. Zmienia to kolejność z 2026-12-23. |
| 2026-12-24 | Na razie jedna kończyna w ruchu: następna czeka, aż poprzednia złapie chwyt ([C4](concerns/2026-12-22-zagadki-czemu-pozycja-jest-zla.md)). |
| 2026-12-24 | Sygnały zmęczenia (3.2) przyjęte, choć znaczenie pulsującej ręki nie jest dla właściciela jasne ([C15](concerns/2026-12-24-zagadki-zmeczenia.md#c15-scena-1-nic-nie-widać)). |
| 2026-12-24 | Research typów ścianek idzie już teraz, równolegle w drugiej sesji i tylko w dokumentach: każdy typ dostaje własny opis. Ściany testowe i docelowe buduje ta sesja. |
| 2026-12-24 | Najpierw dwie ściany testowe według wizji agenta (4.7): fizyka, mechaniki i grywalność. Research prawdziwych ścianek i docelowe ściany dopiero potem (4.8). |
| 2026-12-24 | Jedna ze ścian to szybka wspinaczka i od niej zaczynamy: [Sprint](climbing-wall-types/propozycja-scian.md#1-sprint). Kolejność dwóch pozostałych (Trzy fale, Zapora) to dalej propozycja. |
| 2026-12-24 | Pierwszą ścianę testową (Sprint) robimy przed ragdollem i liną, żeby na niej sprawdzać fizykę, grywalność i strojenie. Druga czeka na 3.6–3.8. |
| 2026-12-24 | Dochodzi skok (3.12), jeszcze przed ragdollem. Trzymasz A i celujesz, puszczasz i skaczesz, a postać łapie sama, jeśli dosięga. Zasięg ok. 1 m. Skok jest skrótem na całej ścianie, a w 1–2 miejscach jedyną drogą, ale nie może być sposobem na wygranie każdej gry. |
| 2026-12-25 | Zła technika (na przykład pająk na zgiętych nogach) jest dozwolona i pożądana, bo daje graczowi wybór. Musi jednak kosztować, przede wszystkim siły nóg ([C22](concerns/2026-12-25-pajak-na-sprincie.md#c22-pająk-ma-kosztować)). Robimy to teraz, jako nowy punkt 3.13. |
| 2026-12-25 | Nogi poprawiamy przed ragdollem (3.14), bo upadek zaczyna się z tej samej pozy ([C23](concerns/2026-12-25-pajak-na-sprincie.md#c23-nogi-obracają-się-nienaturalnie)). |
| 2026-12-26 | Po upadku postać wraca na ostatnie dobre chwyty, a nie o stałą wysokość ([3.7](plans/etap-3/3.7-lina-i-powrot.md)). |

## Jak aktualizować

- Podpunkt skończony: zaznacz go tutaj i zamknij jego plan w tym samym commicie co pracę ([zasady](plans/README.md)).
- Postęp wewnątrz podpunktu odhaczamy w planie, nie tutaj.
- Nowa wątpliwość właściciela: zapisz ją w [docs/concerns](concerns/README.md) razem z wyjaśnieniem i stanem.
- Nowa decyzja właściciela: dopisz wiersz z datą i popraw dokument, którego dotyczy.
