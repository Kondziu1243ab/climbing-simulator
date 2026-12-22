# Zagadki: czy widać, czemu pozycja jest zła

**Data:** 2026-12-22 · **Plan:** [2.7](../plans/etap-2/2.7-widac-czemu-pozycja-jest-zla.md) · **Stan testu:** niezdany po dwóch próbach

## Stan wątpliwości

| Nr | Wątpliwość | Stan (2026-12-22) | Gdzie wraca |
|---|---|---|---|
| [C1](#c1-łokieć-ucieka-w-dół) | Łokieć ucieka w dół | otwarte, błąd | 2.7, dziś zapisany w 5.3 |
| [C2](#c2-postać-wygląda-stabilnie-a-ręka-drży) | Postać wygląda stabilnie, a ręka drży | otwarte, wada pozy | 2.7 |
| [C3](#c3-drżenie-jest-za-mocne) | Drżenie jest za mocne | otwarte, raz osłabione | 2.7 |
| [C4](#c4-wiszenie-na-dwóch-kończynach) | Czy pozwalać na wiszenie na dwóch kończynach? | do decyzji | 3.5 |
| [C5](#c5-żółty-okrąg-wygląda-jak-utrata-staminy) | Żółty okrąg wygląda jak utrata staminy | otwarte | 3.2 |
| [C6](#c6-druga-noga-nie-jest-prosta) | Druga noga nie jest prosta | otwarte | 2.7 |
| [C7](#c7-bujanie-i-brak-symetrii) | Bujanie i brak symetrii | wyjaśnione | 3.5, a łokieć w C1 |
| [C8](#c8-drży-ręka-która-nic-nie-trzyma) | Drży ręka, która nic nie trzyma | naprawione | – |
| [C9](#c9-jaki-jest-cel-tego-testu) | Jaki jest cel tego testu? | wyjaśnione | następna próba |

**Główny wniosek:** kłopotem nie są okręgi, tylko poza. Sygnały mówią „ta ręka dźwiga za dużo", a ciało wygląda, jakby stało wygodnie.

**Czeka na decyzję właściciela:** czy najpierw poprawić pozę (C1, C2, C6) i osłabić drżenie (C3), czy od razu przejść do zmęczenia (3.1).
Propozycja: najpierw poza. Zmęczenie dołoży kolejne sygnały do obrazu, którego dziś nie da się dobrze odczytać.

## Co testowaliśmy

Czy gracz bez tłumaczenia i bez liczb widzi, która kończyna ma kłopot i dlaczego. Oczekiwaliśmy trafnej odpowiedzi w 5 z 6 scen.
Odpowiedzi z drugiej próby ([nagranie](2026-12-22-zagadki/proba-2.mp4)):

| Scena | Co się w niej dzieje | Co zobaczył właściciel | Zgodne? |
|---|---|---|---|
| 1 | lewa stopa w górze, prawa ręka na granicy małego chwytu | drżenie po zdjęciu nogi, zaburzona równowaga | w dużej części |
| 2 | lewa ręka w górze, prawa stopa się ślizga i nie odciąża prawej ręki | drżenie przez ślizgającą się stopę | tak |
| 3 | trzyma lewa strona, ciało otwiera się jak drzwi | odchylenie do tyłu | częściowo |
| 4 | lustrzane odbicie sceny 2 | prawie to samo co w scenie 2 | bez osobnej odpowiedzi |
| 5 | lustrzane odbicie sceny 3 | odchylenie do tyłu na dwóch kończynach | częściowo |
| 6 | prawa ręka na chwycie odwróconym do góry nogami, brak równowagi | bujanie, drży prawa ręka, powód nieznany | nie |

Liczby poniżej pochodzą z symulacji tych samych scen. „Ciężar" to siła na kończynie w ciężarach ciała.

## Nagrania i zrzuty

- [Druga próba](2026-12-22-zagadki/proba-2.mp4) (33 s): do niej odnoszą się numery scen i liczby w tym pliku.
- [Pierwsza próba](2026-12-22-zagadki/proba-1.mp4) (33 s): starsza wersja, sprzed poprawek z commita `b81bdfb`. Jej scena 1 była inna (lewa ręka na chwycie
  pod złym kątem).

Każda scena trwa 5,5 s, a ruch zaczyna się po ok. 1,2 s. Zrzuty są z drugiej próby, ok. 3,7 s od początku sceny. Okrąg żółty: kończyna blisko granicy.
Czerwony: powód kłopotu. Zielony: chwyt, który kończyna zaraz złapie. Drżenie i skok łokcia widać tylko na nagraniu.

| Scena 1 (0:00) | Scena 2 (0:05) | Scena 3 (0:11) |
|---|---|---|
| ![Scena 1](2026-12-22-zagadki/scena-1.png) | ![Scena 2](2026-12-22-zagadki/scena-2.png) | ![Scena 3](2026-12-22-zagadki/scena-3.png) |
| Prawy łokieć nad barkiem, lewy pod nim (C1). Głęboki kucak (C6) | Ręka z całym ciężarem jest mocno zgięta (C2) | Ciało otwarte jak drzwi (C4) |

| Scena 4 (0:16) | Scena 5 (0:22) | Scena 6 (0:27) |
|---|---|---|
| ![Scena 4](2026-12-22-zagadki/scena-4.png) | ![Scena 5](2026-12-22-zagadki/scena-5.png) | ![Scena 6](2026-12-22-zagadki/scena-6.png) |
| Odbicie sceny 2, trzymającą rękę zasłania ciało (C2) | Odbicie sceny 3 (C4) | Wychylenie w lewo, okrąg przy lewej stopie (C5, C7) |

## Jak wrócić do tego wątku

Nic z poprawek jeszcze nie zaczęto. Wystarczy przeczytać ten plik i plan 2.7.

1. **Decyzja właściciela:** najpierw poza (C1, C2, C6), czy od razu 3.1. Osobno C4.
2. Jeśli poza: łokieć (C1), potem ręka pod ciężarem (C2) i kucanie (C6), a na końcu ocena siły drżenia (C3).
3. Trzecia próba: sceny z głównej ściany, jedno zdanie o celu przed oglądaniem, nowe nagranie obok tych.

Sceny drugiej próby, żeby dało się je odtworzyć (x, y w metrach na ścianie, stopnie na y = 0,1):

| Scena | Ściana | Ręce | Stopy | Ruch |
|---|---|---|---|---|
| 1 | pion | `SmallEdge`, x ±0,18, y 1,1 | `Foothold`, x ±0,18 | lewa stopa w górę |
| 2 | pion | `Jug`, x ±0,25, y 1,5 | `Smear`, x ±0,2 | lewa ręka w górę |
| 3 | 30° | tylko lewa: `Jug`, x −0,25, y 1,5 | tylko lewa: `Foothold`, x −0,2 | gałka bioder w prawo |
| 4 | 5° | jak w 2 | jak w 2 | prawa ręka w górę |
| 5 | 20° | tylko prawa: `Jug`, x 0,25, y 1,5 | tylko prawa: `Foothold`, x 0,2 | gałka bioder w lewo |
| 6 | 10° | lewa `Jug`, prawa `Edge` obrócona o 180°, x ±0,25, y 1,5 | `Foothold`, x ±0,2 | lewa ręka w górę |

## Wątpliwości

### C1. Łokieć ucieka w dół

- **Właściciel:** w scenie 1 łokieć ucieka w dół, „to jakiś bug".
- **Wyjaśnienie:** tak, to błąd. Gdy dłoń jest ok. 30 cm od barku, łokieć ustawia się nad barkiem (w scenie 1 o 13–21 cm wyżej), a potem potrafi
  przeskoczyć o ok. 40 cm w dół. Kierunek zgięcia jest wtedy prawie dowolny i mały ruch ciała go odwraca. Na głównej ścianie kierunek łokcia
  zmienia się skokiem w ok. 130 krokach symulacji podczas trzyminutowego przejścia.
- **Wniosek:** odłożenie tego do planu postaci (5.3) było błędem. To widać już na kapsułach i miesza się z drżeniem.
- **Stan:** otwarte (2026-12-22).
- **Dotyczy:** [dokument 02](../analiza/02-fizyka-w-naszej-grze.md), sekcja 3 (poza) · [dokument 04](../analiza/04-plansze-testowe-i-szkielet.md), sekcja 1 (szkielet) ·
  plany [2.7](../plans/etap-2/2.7-widac-czemu-pozycja-jest-zla.md) i [5.3](../plans/etap-5/5.3-podpiecie-postaci.md) ·
  kod: `SkeletonPose` (`SolveLimb`, `TwoBone`, `LimitJointSwing`)

### C2. Postać wygląda stabilnie, a ręka drży

- **Właściciel:** w pierwszej próbie nie było wiadomo, czemu ręka drży. W drugiej: gdyby stopa była stabilna, scena 2 wyglądałaby na stabilną,
  wyprostowaną pozycję, a taka nie powinna powodować drżenia.
- **Wyjaśnienie:** to prawda i symulacja mówi to samo. Ta sama poza na zwykłych stopniach daje ręce 22% ciężaru i zero drżenia. Na śliskich
  stopniach ręka dźwiga 100%, a stopa ok. 20%. Drżenie jest więc uzasadnione, ale poza tego nie pokazuje: postać trzyma cały ciężar
  na jednej, mocno zgiętej ręce. Prawdziwy wspinacz wisiałby niżej, na ręce prawie prostej.
- **Wniosek:** gdy ręka dźwiga dużo, ciało powinno opaść, a ręka się wyprostować. Wybór miejsca bioder nie widzi dziś, że zgięta ręka męczy.
  To przypuszczenie co do przyczyny, jeszcze niesprawdzone zmianą w kodzie.
- **Stan:** otwarte (2026-12-22).
- **Dotyczy:** dokument 02, sekcja 3 („Ciężar ciała, czyli co chroni przed lewitacją") i sekcja 4 (siły) ·
  [dokument 03](../analiza/03-biomechanika.md) (pomiary wspinaczy) · plany 2.7 i [2.4](../plans/etap-2/2.4-p3-stopy-na-tarcie.md) ·
  kod: `HipPlanner`, `BodyMotion` (opadanie)

### C3. Drżenie jest za mocne

- **Właściciel:** za mocne w obu próbach. W scenie 3 drugiej próby jest w porządku.
- **Wyjaśnienie:** po pierwszej próbie ruch łokcia spadł z 20 do 9 mm. W scenie 1 sygnał od razu dochodzi do pełnej siły, bo ręka jest na granicy
  chwytu. Możliwe, że wrażenie wzmacnia skaczący łokieć (C1), ale tego nie zmierzyliśmy.
- **Wniosek:** najpierw naprawić C1, potem ocenić samo drżenie i w razie potrzeby osłabić je jeszcze raz.
- **Stan:** otwarte (2026-12-22).
- **Dotyczy:** dokument 02, sekcja 5 (próg drżenia 0,6–1,0) · [dokument 01](../analiza/01-cairn-fizyka-wspinaczki.md), sekcje 6 i 7 (sygnały w Cairn) ·
  plany 2.7 i [3.2](../plans/etap-3/3.2-drzenie.md) · kod: `FeedbackMotion`, `ClimberFeedback`

### C4. Wiszenie na dwóch kończynach

- **Właściciel:** czy sceny 3 i 5 to odchylenie do tyłu? Czy w ogóle chcemy na to pozwalać? Czy w Cairn odrywa się tylko jedną kończynę naraz?
- **Wyjaśnienie:**
  - **Co widać:** ciało obraca się jak drzwi na zawiasach, wokół ręki i nogi, które trzymają. Ściana jest przewieszona, więc wygląda to jak
    odchylenie do tyłu. Obie sceny ustawiliśmy sztucznie: postać zaczyna w nich bez dwóch chwytów.
  - **U nas:** przycisk wybiera jedną kończynę. **Sprostowanie:** to nie znaczy, że trzy zawsze trzymają. Gdy gracz szybko wybierze następną,
    poprzednia jest jeszcze w drodze. Przy zmianie co 0,15–0,3 s postać trzyma się dwoma kończynami przez 15–22% czasu, a przy szaleńczym
    wciskaniu co 0,05 s nawet jedną. Blokada chroni tylko ostatni chwyt.
  - **Cairn:** kończynami rusza się osobno ([Kotaku](https://kotaku.com/cairn-review-game-bakers-haven-impressions-furi-2000664121)).
    Nie znaleźliśmy potwierdzenia, czy postać może tam wisieć na dwóch.
  - **New Heights:** osobne wyślizgiwanie się kończyn myliło graczy i twórcy z niego zrezygnowali.
- **Wniosek:** propozycja: gracz nie może sam puścić dwóch kończyn naraz. Trzeba zdecydować, czy następna ma czekać, aż poprzednia złapie. To
  spowolni bardzo szybką grę. Czy kończyna może się wyślizgnąć, rozstrzyga 3.5.
- **Stan:** do decyzji (2026-12-22). Zachowanie Cairn dalej do sprawdzenia.
- **Dotyczy:** dokument 02, sekcja 4 („jedna kończyna w ruchu, trzy trzymają"), sekcja 5 (tempo) i sekcja 6 (sterowanie) · dokument 01, sekcje 2 i 10 ·
  plany [2.5](../plans/etap-2/2.5-p10-drzwi-od-stodoly.md), [3.4](../plans/etap-3/3.4-tempo-i-zapas-laski.md),
  [3.5](../plans/etap-3/3.5-odpadniecie.md) i [8.1](../plans/etap-8/8.1-strzepywanie.md) · kod: `LimbControl.Select`

### C5. Żółty okrąg wygląda jak utrata staminy

- **Właściciel:** w scenie 6 stopa robi się żółta „i tracimy staminę".
- **Wyjaśnienie:** staminy jeszcze nie ma. Żółty znaczy, że kończyna jest teraz blisko granicy. W scenie 6 stopa dostaje chwilami 110–130% ciężaru
  ciała, bo ciało się na nią przechyla.
- **Wniosek:** to naturalne skojarzenie. Gdy dojdzie zmęczenie, „blisko granicy" i „zmęczona" muszą wyglądać wyraźnie inaczej.
- **Stan:** otwarte (2026-12-22).
- **Dotyczy:** dokument 02, sekcja 4 (trzy miary, których nie mieszamy) i sekcja 5 (zmęczenie) · plany
  [3.1](../plans/etap-3/3.1-zmeczenie.md) i 3.2 · kod: `HoldHighlight`

### C6. Druga noga nie jest prosta

- **Właściciel:** w scenie 1 noga, która została na stopniu, jest zgięta. Dlaczego? Zdjęcie drugiej nogi mogłoby uzasadniać drżenie.
- **Wyjaśnienie:** chwyty na ręce są w tej scenie tylko metr nad stopniami, więc postać kuca (kolano 31–49°). Przy chwytach 40 cm wyżej kolano
  ma 123–125°, a drżenie znika. Co do drżenia właściciel ma rację: po zdjęciu lewej stopy prawa ręka dźwiga 45% ciężaru zamiast 19%, a to granica
  małego chwytu.
- **Sprostowanie:** najpierw uznaliśmy tę scenę za sztuczną. Pomiar temu przeczy. Na głównej ścianie kolano stojącej nogi ma poniżej 50° przez
  29–40% czasu (zależnie od tempa automatu), a ręce są najwyżej 1,05 m nad stopami przez 11–12% czasu na czterech chwytach.
- **Wniosek:** głęboki kucak to częsta poza w głównym trybie, więc uwaga jest ważniejsza, niż się wydawało. Trzeba sprawdzić, czy bierze się
  z układu chwytów, czy z wyboru miejsca bioder. Przyczyny jeszcze nie znamy.
- **Stan:** otwarte (2026-12-22).
- **Dotyczy:** dokument 02, sekcja 3 (wybór miejsca bioder) · dokument 04, sekcja 1 · plan 2.7 · kod: `HipPlanner`

### C7. Bujanie i brak symetrii

- **Właściciel:** scena 6 jest bardzo dziwna. Postać buja się w lewo i w prawo, a po prawej ręka drży mocniej. Skąd ta różnica?
- **Wyjaśnienie:**
  - **Bujanie:** prawa ręka trzyma chwyt odwrócony do góry nogami na przewieszeniu, więc nie ma równowagi. Brakuje do 0,28 ciężaru ciała,
    a tolerancja to 0,08. Postać powinna spaść, ale odpadania jeszcze nie ma.
  - **Asymetria:** częściowo prawdziwa, bo trzyma tylko prawa ręka. Sygnał drżenia jest jednak cały czas taki sam (pełny). Po prawej dłoń jest
    14–24 cm od barku i dochodzi błąd łokcia (C1).
- **Wniosek:** sama scena nie wymaga poprawki. W 3.5 taka pozycja kończy się odpadnięciem. W głównym trybie zły kąt nie zdarza się wcale.
- **Stan:** wyjaśnione (2026-12-22).
- **Dotyczy:** dokument 02, sekcja 4 (`residual`, jakość chwytu) i sekcja 5 (zapas łaski) · plany 3.5 i
  [8.2](../plans/etap-8/8.2-przewieszenia.md) · kod: `Balance`, `BodyMotion`

### C8. Drży ręka, która nic nie trzyma

- **Właściciel (pierwsza próba):** w scenie 3 trzyma się lewa strona, a drży prawa, „brzmi to jak błąd".
- **Wyjaśnienie:** to był błąd pozy, a nie sygnał. Nadgarstek i kostka prostowały się skokami, więc łokieć prawie prostej ręki odskakiwał
  o centymetry.
- **Wniosek:** prostowanie jest płynne, a wolna kończyna wisi ze stałą długością. Szarpnięcie wolnej ręki spadło z 27 do 4 mm na klatkę.
  W drugiej próbie drżenie w scenie 3 było już dla właściciela w porządku.
- **Stan:** naprawione (2026-12-22, commit `b81bdfb`), pilnują tego trzy testy w `FeedbackTests`.
- **Dotyczy:** dokument 02, sekcja 3 · plany 2.5 i 2.7 · kod: `SkeletonPose`, `BodyMotion.KeepLength`

### C9. Jaki jest cel tego testu?

- **Właściciel:** co testujemy i czego oczekujemy?
- **Wyjaśnienie:** cel jest wyżej, w „Co testowaliśmy". Ma znaczenie, bo w etapie 3 dojdzie spadanie. Gracz, który nie rozumie, czemu spadł,
  uzna grę za niesprawiedliwą.
- **Wniosek:** nie powiedzieliśmy tego przed próbą, sceny 3, 5 i 6 nie zdarzają się w głównym trybie. Przed następną próbą: jedno zdanie o celu
  i sceny z głównej ściany. Właściciel zna już znaczenie znaków, więc jego wynik będzie mniej miarodajny niż wynik nowej osoby.
- **Stan:** wyjaśnione (2026-12-22).
- **Dotyczy:** dokument 01, sekcje 6 i 7 · plany 2.7, 3.5 i [6.6](../plans/etap-6/6.6-nauka-i-czytelnosc.md)
