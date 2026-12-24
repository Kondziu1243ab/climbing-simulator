# Plansze testowe i szkielet postaci

Pierwszy etap w Unity: **płaskie plansze z chwytami i szkielet postaci, bez grafiki**. Cel to dopracować samą
fizykę. Każda plansza sprawdza jedno zjawisko, więc gdy coś się psuje, od razu wiadomo co.

Wszystko poniżej przeszło już przez symulację: [`modele/test_boards.py`](modele/test_boards.py) (ok. 15 s). Łączy ona
szkielet, wybór pozycji bioder, solver sił i zmęczenie. Te same plansze i oczekiwania przenosimy potem do testów w Unity.

## 1. Szkielet

Wzrost 1,75 m, masa 70 kg. Realistyczne proporcje są potrzebne od pierwszego dnia, bo decydują o zasięgu i siłach.

| Segment | Długość | Masa (% ciała) | Środek masy od początku segmentu |
|---|---|---|---|
| Głowa z szyją | 0,32 m | 6,94 | 50% |
| Tułów (biodra–barki) | 0,50 m | 43,46 | 43% (od góry) |
| Ramię ×2 | 0,28 m | 2,71 | 58% |
| Przedramię ×2 | 0,27 m | 1,62 | 46% |
| Dłoń ×2 | 0,10 m do środka chwytu | 0,61 | 79% |
| Udo ×2 | 0,42 m | 14,16 | 41% |
| Podudzie ×2 | 0,43 m | 4,33 | 44% |
| Stopa ×2 | 0,25 m | 1,37 | 44% |

Masy i środki mas: de Leva 1996, mężczyźni ([tabela](http://oregonstate.edu/instruct/exss323/CM_Lab/bsp_deleva.htm)).
Długości zaokrągliliśmy sami do wzrostu 1,75 m.

- **Zasięg:** bark–chwyt 0,65 m, biodro–czubek buta 0,94 m. Rozstaw barków 0,38 m, bioder 0,18 m.
- **Środek ciężkości** liczymy co krok ze wszystkich segmentów. Model w Pythonie upraszcza go do punktu
  16 cm nad biodrami. To średnia z symulacji w Unity (P1: 19 cm, P6: 13 cm), wyżej niż w staniu, bo ręce są w górze.
- **Kości:** układ Humanoid w Unity (minimum 15 kości), żeby później podmienić szkielet na realistyczny model
  bez zmian w kodzie. Na start kapsuły w kolorach: lewa strona niebieska, prawa pomarańczowa, wybrana kończyna jaśniejsza.
- **Ragdoll:** tułów dzielimy na miednicę, brzuch i klatkę. Inaczej ma 30 kg przy 1,9 kg ramienia, a Unity
  odradza różnice mas rzędu 10:1.
- **Styl wspinania to parametry** (zasięg, gibkość, siła rąk), jak Marco w Cairn. W wyścigu obaj gracze mają te same.

## 2. Plansze

Chwyty co 0,35 m w pionie, ręce ±0,25 m, stopnie ±0,20 m od osi. Ruch 1 s i 0,4 s stabilizacji.
„Energia" to najniższa energia kończyny w trakcie przejścia (1 = wypoczęta).

| Plansza | Uczy / sprawdza | Wynik w symulacji |
|---|---|---|
| **P1** Drabinka z klam, pion | Samo poruszanie. Ma być przyjemne i prawie bez zmęczenia | Góra, energia 0,99 |
| **P2** Krawądki 20 mm / małe | Mniejszy chwyt męczy szybciej | Góra, 0,95 / 0,94 |
| **P3** Klamy, stopy na gładkiej ścianie | Nogi są ważniejsze od rąk | Spada w 6. ruchu (Unity z tym samym zmęczeniem też, bez niego góra) |
| **P4** Zegar: ten sam chwyt obrócony co 45° | **Orientacja decyduje** | Wykorzystanie 0,24 prosto, 0,41–0,67 od 90° w górę (15°). W Unity 8° i klamy między parami: 0,21 prosto, 0,30–0,45 |
| **P5** Oblaki, pion / 15° | Trzymają, dopóki ciało jest pod nimi | Góra, 0,64 (przed grupą 4: 0,36) / spada od razu |
| **P6** Przewieszenie: klamy 45°, krawądki 30° | Przewieszenie obciąża ręce | Góra, 0,82 / 0,62 |
| **P7** Małe krawądki 25,5°, bez / z odpoczynkiem | Po co szukać klam i strzepywać ręce | Spada w 18. z 28 / góra |
| **P8** To samo co P6 w różnym tempie | Za wolno męczy, za szybko zrywa | 2 s: 0,48 · 1 s: 0,62 · 0,4 s: spada |
| **P9** Daleki chwyt | Najpierw nogi wyżej, potem ręka | Nie sięga / sięga |
| **P10** Drzwi od stodoły, 30° | Przesunięcie bioder ratuje równowagę | Brak równowagi 0,11 → 0 (Unity 0,10 → 0, automat bioder robi to sam) |
| **P11** Komin | Rozpieranie między ścianami | Trzyma bez specjalnego kodu (0,00, na jednej ścianie 0,82). Unity: tylko test solvera |
| **P12** Przerwa 0,9 m | [Skok](05-skok.md): innej drogi nie ma | Unity: ośmiu z ośmiu graczy skacze i idzie dalej, bez skoku 0 z 24 kolejności ruchów |
| **P12d** Przerwa 1,3 m | Za daleko, kolor mówi to przed skokiem | Unity: każdy spada, powód „skok był za krótki” |
| **P13** Skok 0,6 m w bok i 0,5 m w górę | Ciało wychyla się po złapaniu jak wahadło | Unity: ośmiu z ośmiu. Da się też przejść zwykłymi ruchami |

Kolejność budowy: P1 → P9 → P4 → P3 → P2 → P6 → P10 → P7 → P8 → P5 → P11. Najpierw ruch i zasięg, potem siły, na końcu tempo.
P7 rozróżnia oba warianty tylko w zakresie ok. 25–26° (przed wzmocnieniem małej krawądki 2026-12-23: 16–17,5°). Niżej przechodzą oba, wyżej spadają oba.

## 3. Co symulacja już znalazła

1. **Chwyt do góry nogami trzymał jak prosty.** Bilans sił nie wie, w którą stronę ciągnie ręka. Naprawia to
   *jakość chwytu*: kąt między osią kończyny a kierunkiem, w którym chwyt oddaje siłę. Sama z siebie daje też
   prawdziwą technikę: do bocznego chwytu trzeba się odchylić, a podchwyt działa dopiero, gdy biodra są wysoko.
2. **Szybkie ruchy oszukiwały fizykę.** Krawądki w 30° nie do przejścia w normalnym tempie dawały się przebiec.
   Potrzebne są trzy rzeczy: bezwładność ciała, świeży chwyt, który łapie pełną siłę po 0,3 s, i zapas łaski, który
   wraca 4 razy wolniej, niż znika. Zmiana `ANTI_SPAM = False` w skrypcie pokazuje, co się dzieje bez dwóch ostatnich.
3. **Tempo ma złoty środek**, i to zależny od trudności. Na klamach w pionie opłaca się pędzić. Na krawądkach w 30°
   najlepiej ruszać się co ok. 0,5 s, a przy 0,4 s już się odpada. To gotowe napięcie wyścigu.
4. **Oblak z pierwszej wersji był nie do utrzymania** nawet w pionie. Preset poprawiony.

## 4. Czego symulacja nie powie

Czy ruch sprawia frajdę, czy czuć ciężar, czy sterowanie jest czytelne i czy poza wygląda naturalnie. Nie ma w niej
łokci, kolan, skrętu tułowia ani płynnego ruchu między pozycjami. To sprawdzamy na padzie, zaczynając od P1.

## 5. Podgląd do strojenia (robimy razem z P1)

Rysowane na planszy: strzałki sił na każdej kończynie, środek ciężkości, kolor chwytu według jakości, pasek energii
każdej kończyny, liczby `residual` i zapas łaski. Suwaki wszystkich parametrów z dokumentu 02 w trakcie gry.
Cairn ma taki sam podgląd dla programistów (E, C, tempo staminy).
