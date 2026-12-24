# Propozycja: trzy ściany do gry i kolejność prac

Trzy pionowe ściany po 25 m, każda o innym charakterze, oparte na [prawdziwych ściankach](README.md). Właściciel przyjął kierunek 2026-12-24.
**Układy niżej to szkice:** przeszły próbę w modelu w Pythonie, ale nie w grze. Wyjątek: wersja testowa Sprintu stoi w grze od 2026-12-25, a co się w niej zmieniło, mówi [wynik w planie 4.7](../plans/etap-4/4.7-dwie-sciany-testowe.md#wynik-ściany-sprint-2026-12-25).

## W skrócie

| Kolejność | Ściana | Charakter | Prawdziwy wzór | Co musi być gotowe |
|---|---|---|---|---|
| **1** | [Sprint](#1-sprint) | **szybka wspinaczka:** same duże chwyty, żadnych postojów | [ściana na czas](na-czas.md) | układanie pojedynczych chwytów |
| **2** | [Trzy fale](#2-trzy-fale) | siła: coraz trudniejsze chwyty i trzy miejsca na oddech | [pojedynek](prowadzenie.md) | 1 oraz upadek i lina (3.5–3.8) |
| **3** | [Zapora](#3-zapora) | wybór: trzy razy krótko i trudno albo dłużej i łatwo | [wysokie ściany](wysokie-sciany.md), [rozrywkowe](rozrywkowe.md), [spray wall](spray-wall.md) | 1 i 2 oraz ściana z kilkoma drogami |

**Decyzja właściciela z 2026-12-24: jedna ze ścian to szybka wspinaczka i od niej zaczynamy.** Dlaczego to dobry początek:

- wymaga w kodzie najmniej: pojedynczych chwytów, a skrót można dodać później,
- prawie nie męczy, więc nie czeka na strojenie zmęczenia, upadek i linę,
- najszybciej pokaże, czy samo ściganie się bawi, a to serce gry,
- jest najprostsza dla nowego gracza.

Kolejność dwóch pozostałych ścian to nadal nasza propozycja.

## Wspólne zasady

- **Wymiary:** 25 m wysokości, 3 m szerokości, pion, przycisk na szczycie. Tak jak dzisiejsza ściana, więc czasy da się porównać.
- **Pojedyncze chwyty** zamiast par w rzędach. Ręce idą na zmianę, a kolor prowadzi wzrok.
- **Następny chwyt najwyżej 0,6 m nad drugą ręką.** Rzędy co 0,6 m działają w grze, co 0,7 m już nie ([pomiar](../plans/etap-2/2.10-glowny-tryb.md#co-już-wiemy)).
- **Półka** to dwie klamy obok siebie nad dobrymi stopniami. Miejsce na oddech, międzyczas i dobry punkt powrotu po upadku ([3.7](../plans/etap-3/3.7-lina-i-powrot.md)).
- **Każdy odcinek ma nazwę i jeden pomysł,** który widać z dołu.
- Obaj gracze mają dokładnie tę samą ścianę. Niczego nie losujemy.

## Jak wyglądają

Same chwyty dla rąk. Jeden znak to 25 cm w bok i 50 cm w górę:

```text
          SPRINT          TRZY FALE           ZAPORA
25 m |     M     |   |     M     |   |     M     |
     |    O      |   |    e      |   |   bo      |
     |           |   |      2    |   |     bo    |
     |      O    |   |    e      |   |   e  O    |
     |    o      |   |      E    |   |     2 oo  |
     |     o     |   |    e      |   |   b     O |
     |    O      |   |      2    |   |     b o o |
     |      O    |   |    e      |   |   e   O   |
     |     o     |   |      E    |   |     2o  o |
     |      o    |   |    O O    |   |   b    O  |
20 m |    O      |   |    B B    |   |     boo   |
     |    O      |   |    b      |   |    O O    |
     | O   o     |   |      b    |   |    o      |
     |   O   o   |   |    B      |   |   S  o    |
     |  o        |   |      B    |   |      o    |
     |    oo     |   |    b U    |   |    o      |
     |   O   o   |   |    B      |   |       S   |
     |    Oo     |   |    b B    |   |    o o    |
     |  o    o   |   |      b    |   |   S       |
     |    oo     |   |    O O    |   |      o    |
15 m |   O   o   |   |    P      |   |    O O    |
     |  o O      |   |      P    |   |   oEO     |
     |    o      |   |    3 p    |   |   o  3    |
     |   O       |   |    P      |   |   obO     |
     |     O     |   |      P    |   |     OE    |
     |   o       |   |    3      |   |    3      |
     |     o     |   |      p    |   |     ob    |
     |    O      |   |    P P    |   |    E  O   |
     |       O   |   |    3      |   |      3 O  |
     |     o     |   |      p    |   |    b o    |
10 m |       o   |   |    P      |   |     o  O  |
     |     O     |   |      P    |   |      EO   |
     |      O    |   |    O O    |   |   POoO    |
     |    o      |   |    e e    |   |        O  |
     |     o     |   |    E      |   |    P  o   |
     |    O      |   |      E    |   |  p     oO |
     |      O    |   |    e      |   |    p     O|
     |    O      |   |      e    |   |  P     o O|
     |     O     |   |    E      |   |    P   o  |
     |   o       |   |      E    |   |  p    o  O|
 5 m |     o     |   |    e      |   |    p    O |
     |   O       |   |      e    |   |  P    oO  |
     |     O     |   |    E E    |   |    P o    |
     |    o      |   |    O      |   |    O  O   |
     |      o    |   |      O    |   |      O    |
     |    O      |   |    O      |   |    O      |
     |      O    |   |      O    |   |      O    |
     |    O O    |   |    O O    |   |    O O    |
     |           |   |           |   |           |
```

`O` klama · `o` miniklama · `E` krawądka · `e` mała krawądka · `S` boczny · `P` ściskacz szeroki · `p` ściskacz wąski · `b` oblak łagodny · `B` oblak stromy ·
`3` `2` dziurki · `U` podchwyt · `M` przycisk

## 1. Sprint

**Odczucie:** pędzisz. Każdy chwyt jest dobry, więc liczy się tylko tempo, kolejność kończyn i to, czy znasz drogę na pamięć.

To nasza wersja [ściany na czas](na-czas.md). Bierzemy z niej **linię**: chwyty układają się w podobny wąż, łagodniejszy i rozciągnięty z 15 na 25 m. Odstępów nie bierzemy, bo tam
trzeba skakać, więc u nas chwyty są gęściej.

| Metry | Odcinek | Chwyty | Pomysł |
|---|---|---|---|
| 1,5–6,5 | Start | `Jug`, `MiniJug` | pierwsze metry prawie prosto, żeby od razu złapać rytm |
| 6,5–14,5 | Środek | `Jug`, `MiniJug` | wąż w prawo i w lewo. Ciało cały czas się przenosi |
| 14,5–19,1 | **Łuk albo skrót** | `Jug`, `MiniJug` | droga odbija mocno w lewo (10 chwytów). Skrót idzie prosto w górę (8), ale sięgi są dłuższe |
| 19,1–25 | Finisz | `Jug`, `MiniJug` | prosto do przycisku |

**Bez półek i bez zmian:** jeden układ na zawsze, na którym liczą się rekordy. Odliczanie i przycisk na szczycie gra już ma.

**O wyniku decyduje:** tempo i brak pomyłek. **Dla kogo:** dla każdego. Nowy gracz dojdzie na górę, a dobry będzie urywał sekundy.

## 2. Trzy fale

**Odczucie:** walka. Każda fala łapie inaczej, trzecia najmocniej, a półki kuszą, żeby zostać na nich dłużej, niż wypada.

| Metry | Odcinek | Chwyty | Pomysł |
|---|---|---|---|
| 1,5–3,5 | Wejście | `Jug` | dwa spokojne oddechy przed pierwszą falą |
| 3,5–9 | Fala 1: krawądki | `Edge`, `SmallEdge` | małe stopnie, od których ręce dostają więcej |
| 9–9,4 | półka | `Jug` | |
| 9,4–15,3 | Fala 2: ściskacze i dziurki | `PinchWide`, `PinchNarrow`, `Pocket3` | zupełnie inny widok i chwyt niż falę niżej |
| 15,3–15,8 | półka | `Jug` | |
| 15,8–20,5 | Fala 3: oblaki i podchwyt | `SloperEasy`, `Sloper`, `JugUndercling` | najtrudniejsze miejsce w grze. W środku jeden podchwyt, z którego sięga się dalej |
| 20,5–20,9 | półka | `Jug` | ostatnia szansa: odpocząć czy gonić? |
| 20,9–25 | Ostatnie metry | `Edge`, `SmallEdge`, `Pocket2` | zmęczone ręce na najmniejszych chwytach, tuż pod przyciskiem |

**O wyniku decyduje:** kiedy odpocząć. **Dla kogo:** dla kogoś, kto przeszedł już Sprint.

## 3. Zapora

**Odczucie:** przygoda. Betonowa tama zamiast siłowni, trzy półki i trzy rozjazdy. Rywal obok wybrał inaczej i za chwilę okaże się, kto miał rację.

| Metry | Odcinek | Droga bezpieczna | Droga śmiała |
|---|---|---|---|
| 1,5–3,5 | Wejście | `Jug` | wspólne |
| 3,5–9 | **Rozjazd** | po prawej schody z klam, 16 chwytów | po lewej „filar" ze ściskaczy, 10 chwytów |
| 9–9,5 | półka | `Jug` | wspólna |
| 9,5–14,9 | **Chmura** | od klamy do klamy, zygzakiem, 16 chwytów | prosto w górę po krawądkach, oblakach i dziurkach, 10 chwytów |
| 14,9–15,3 | półka | `Jug` | wspólna |
| 15,3–19,4 | Most | `MiniJug`, `Side` | wspólny. Co trzeci chwyt jest boczny, raz z lewej, raz z prawej, więc całe ciało się buja |
| 19,4–19,8 | półka | `Jug` | wspólna |
| 19,8–25 | **Ostatnia decyzja** | łukiem w prawo po klamach, 14 chwytów | prosto pod przycisk po oblakach, dziurkach i małych krawądkach, 10 chwytów |

**O wyniku decyduje:** wybór drogi. Na każdym rozjeździe można zdecydować od nowa, więc jest osiem różnych przejść. **Dla kogo:** dla kogoś, kto zna już swoje mocne strony.

Sceneria zapory to osobna praca z [etapu 5](../plans/etap-5/5.6-silownia-swiatlo-efekty.md). Do tego czasu ściana może stać w siłowni.

## Od czego zacząć

| Krok | Praca | Dlaczego w tym miejscu |
|---|---|---|
| 1 | `Route` układa pojedyncze chwyty | bez tego nie powstanie żadna z trzech |
| 2 | **Sprint** bez skrótu | najprostsza próba, czy koniec drabiny coś daje. Można nagrać i ocenić |
| 3 | druga droga na ścianie i skrót na Sprincie | nowa rzecz w kodzie i w wirtualnym graczu, sprawdzana na jednym miejscu, a nie na trzech |
| 4 | **Trzy fale**, po upadku, linie i planszach trudnych (3.5–3.8) | bez odpadania nie widać, że ta ściana jest trudna |
| 5 | strojenie długości fal i półek | zmęczenie w grze jest mocniejsze niż w modelu, więc liczby wyjdą dopiero w Unity |
| 6 | **Zapora** | korzysta ze wszystkiego, co powstało wcześniej |

**Jak to się ma do planów:**

- [4.7](../plans/etap-4/4.7-dwie-sciany-testowe.md) opisuje ściany testowe „tempo" i „siła". Trzy fale pasują do drugiej prawie dokładnie. Sprint jest prostszy niż „tempo" z tego planu:
  nie ma krawądek ani chwytów bocznych. Obie mogą być pierwszą wersją ścian testowych.
- [4.8](../plans/etap-4/4.8-dwie-docelowe-sciany.md) mówi o **dwóch** docelowych ścianach. Trzecia, Zapora, to zmiana planu.

## Co sprawdziliśmy

Układy zapisaliśmy w [uklady.py](uklady.py) i przeszliśmy je [modelem wspinacza](../analiza/README.md), który liczy zasięg, równowagę i zmęczenie. Bez Unity.

| Ściana i droga | Ruchy rąk / nóg | 0,4 s na ruch | 0,6 s | 1 s | Najsłabsza ręka przy 1 s (1 = wypoczęta) |
|---|---|---|---|---|---|
| **Sprint, cały łuk** | 46 / 66 | **góra** | góra | góra | 0,91 |
| **Sprint, skrót** | 44 / 66 | spada na skrócie | góra | góra | 0,91 |
| Trzy fale | 56 / 66 | spada na wejściu | góra | góra | 0,75, na fali 3 |
| Zapora, bezpiecznie | 66 / 66 | – | góra | góra | 0,93 |
| Zapora, śmiało | 50 / 66 | spada na pierwszym rozjeździe | góra | góra | 0,84 |

- **Sprint to jedyna sprawdzona ściana, którą da się przebiec** przy 0,4 s na ruch. Przy 0,3 s spada się już na starcie, więc pośpiech też ma granicę.
- **Skrót to prawdziwe ryzyko:** kto pędzi, spada na nim. Zysk jest jednak mały, w modelu tylko 2–3 s, więc trzeba go jeszcze poprawić.
- Dziś ściana ma 217 ruchów. Tu jest ich 110–132, bo chwytów dla rąk jest o połowę mniej na jedną drogę.
- **Gracz, który się waha** (2 s na ruch), też przechodzi każdy odcinek z osobna. Na fali 3 zostaje mu połowa sił.
- **Fala 2 męczy w modelu tyle co fala 1.** Jeśli ma być cięższa, trzeba dać więcej wąskich ściskaczy.
- **Śmiała droga na Zaporze jest szybsza o ok. 14 s,** ale męczy bardziej.
- **Usunęliśmy odcinek na samym tarciu.** To, czy gracz spadnie, zależało od drobnej zmiany kroku, a nie od jego decyzji. Dlatego tarcie (`Smear`) to jedyny
  z 14 chwytów, którego tu nie ma.
- **Zwykły chwyt boczny zrzucał gracza, który się wahał.** Przekręcony o 30° już nie, i taki jest w szkicu.

**Ile to potrwa?** 🔵 Szacunek z tempa dzisiejszej ściany, z postojami na półkach i bez upadków:

| | Człowiek (0,6 s na ruch) | Wolno (1 s) |
|---|---|---|
| Sprint | ok. 2:30 | ok. 3:15 |
| Trzy fale | ok. 3:00 | ok. 3:45 |
| Zapora | ok. 3:00 | ok. 3:50 |

Wszystkie mieszczą się w 2–5 minutach.

## Czego jeszcze nie wiemy

- **Czy to samo przejdzie w Unity.** Model nie zna łokci, kolan i przenikania ciała, a zmęczenie w grze jest mocniejsze.
- **Mieszane drogi na Zaporze.** Sprawdziliśmy samą bezpieczną i samą śmiałą, bez sześciu pozostałych.
- **Czy ściany są dość trudne.** W modelu nikt nie odpada, więc nie wiemy, gdzie potknie się człowiek.
- **Czy Sprint ma mieć 25 m, czy 15 m jak na zawodach.** Na 15 m przejście trwałoby [1–2 minuty](../plans/etap-2/2.10-glowny-tryb.md#co-już-wiemy), czyli mniej
  niż przyjęte 2–5. Szkic zakłada 25 m.
- **Ile naprawdę potrwa przejście.** Czasy wyżej to przeliczenie z dzisiejszej ściany, a nie pomiar.
- **Czy stopni nie jest za dużo.** Szkic daje je automatem, co 35 cm. Część mogą zastąpić chwyty po rękach.
- **Czy na podzielonym ekranie widać oba warianty rozjazdu.** Zapora zajmuje w bok 2 m chwytów.
- **Co bawi.** To pokaże dopiero próba na padzie.
