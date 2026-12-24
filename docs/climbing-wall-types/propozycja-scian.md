# Propozycja: trzy ściany do gry i kolejność prac

Trzy pionowe ściany po 25 m, każda o innym charakterze, oparte na [prawdziwych ściankach](README.md). Właściciel przyjął kierunek 2026-12-24.
**Układy niżej to szkice:** przeszły próbę w modelu w Pythonie, ale nie w grze.

## W skrócie

| Kolejność | Ściana | Charakter | Prawdziwy wzór | Co musi być gotowe |
|---|---|---|---|---|
| **1** | [Zygzak](#1-zygzak) | tempo: klamy, długie sięgi, bujanie na boki | [siłownia](wedka-i-autoasekuracja.md), [ściana na czas](na-czas.md) | układanie pojedynczych chwytów |
| **2** | [Trzy fale](#2-trzy-fale) | siła: coraz trudniejsze chwyty i trzy miejsca na oddech | [pojedynek](prowadzenie.md) | 1 oraz upadek i lina (3.5–3.8) |
| **3** | [Zapora](#3-zapora) | wybór: trzy razy krótko i trudno albo dłużej i łatwo | [wysokie ściany](wysokie-sciany.md), [rozrywkowe](rozrywkowe.md), [spray wall](spray-wall.md) | 1 i 2 oraz ściana z kilkoma drogami |

**Zacząć od Zygzaka.** Wymaga jednej nowej rzeczy w kodzie, prawie nie męczy i najszybciej pokaże, czy pojedyncze chwyty bawią bardziej niż dzisiejsza drabina.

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
          ZYGZAK          TRZY FALE           ZAPORA
25 m |     M     |   |     M     |   |     M     |
     |    O      |   |    e      |   |   bo      |
     |      O    |   |      2    |   |     bo    |
     |    o      |   |    e      |   |   e  O    |
     |      o    |   |      E    |   |     2 oo  |
     |    O      |   |    e      |   |   b     O |
     |      O    |   |      2    |   |     b o o |
     |    o      |   |    e      |   |   e   O   |
     |      o    |   |      E    |   |     2o  o |
     |    O      |   |    O O    |   |   b    O  |
20 m |      O    |   |    B B    |   |     boo   |
     |    o      |   |    b      |   |    O O    |
     |      e    |   |      b    |   |    o      |
     |    E      |   |    B      |   |   S  o    |
     |    EEo    |   |      B    |   |      o    |
     |      eE   |   |    b U    |   |    o      |
     |    E o    |   |    B      |   |       S   |
     |      e E  |   |    b B    |   |    o o    |
     |    E Eo   |   |      b    |   |   S       |
     |     E     |   |    O O    |   |      o    |
15 m |      eE   |   |    P      |   |    O O    |
     |    O      |   |      P    |   |   oEO     |
     |      O    |   |    3 p    |   |   o  3    |
     |    O      |   |    P      |   |   obO     |
     |      O    |   |      P    |   |     OE    |
     |           |   |    3      |   |    3      |
     |    O      |   |      p    |   |     ob    |
     |      O    |   |    P P    |   |    E  O   |
     |    O      |   |    3      |   |      3 O  |
     |      O    |   |      p    |   |    b o    |
10 m |    O      |   |    P      |   |     o  O  |
     |    o O    |   |      P    |   |      EO   |
     |      o    |   |    O O    |   |   POoO    |
     |   S       |   |    e e    |   |        O  |
     |      o    |   |    E      |   |    P  o   |
     |    o  S   |   |      E    |   |  p     oO |
     |    o      |   |    e      |   |    p     O|
     |      o    |   |      e    |   |  P     o O|
     |   S       |   |    E      |   |    P   o  |
     |     Oo    |   |      E    |   |  p    o  O|
 5 m |       O   |   |    e      |   |    p    O |
     |     O     |   |      e    |   |  P    oO  |
     |       O   |   |    E E    |   |    P o    |
     |    O      |   |    O      |   |    O  O   |
     |      O    |   |      O    |   |      O    |
     |    O      |   |    O      |   |    O      |
     |      O    |   |      O    |   |      O    |
     |    O O    |   |    O O    |   |    O O    |
     |           |   |           |   |           |
```

`O` klama · `o` miniklama · `E` krawądka · `e` mała krawądka · `S` boczny · `P` ściskacz szeroki · `p` ściskacz wąski · `b` oblak łagodny · `B` oblak stromy ·
`3` `2` dziurki · `U` podchwyt · `M` przycisk

## 1. Zygzak

**Odczucie:** rozpęd. Klama za klamą, całe ciało kołysze się z boku na bok. Kto zna drogę, leci.

| Metry | Odcinek | Chwyty | Pomysł |
|---|---|---|---|
| 1,5–5,5 | Rozbieg | `Jug` | skręca w prawo i wraca, więc od pierwszego ruchu nie jest drabiną |
| 5,5–9,5 | Bujanka | `MiniJug`, `Side` | co trzeci chwyt jest boczny, raz z lewej, raz z prawej. Trzeba się odchylić |
| 9,5–10 | półka | `Jug` | jedyny postój na tej ścianie |
| 10–14,8 | Dalekie sięgi | `Jug` | chwyt co 0,6 m. Najpierw stopy wysoko, potem ręka |
| 14,8–19,6 | **Rozjazd** | `Edge`, `MiniJug` / `SmallEdge`, `Edge` | trawers w prawo i z powrotem (12 chwytów) albo skrót prosto w górę po krawądkach dwóch wielkości (8) |
| 19,6–25 | Sprint | `Jug`, `MiniJug` | nic trudnego. Decyduje, kto jest wypoczęty i nie myli kończyn |

**O wyniku decyduje:** płynność i to, czy opłacił się skrót. **Dla kogo:** pierwsza ściana dla każdego, także do nauki.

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

**O wyniku decyduje:** kiedy odpocząć. **Dla kogo:** dla kogoś, kto przeszedł już Zygzaka.

## 3. Zapora

**Odczucie:** przygoda. Betonowa tama zamiast siłowni, trzy półki i trzy rozjazdy. Rywal obok wybrał inaczej i za chwilę okaże się, kto miał rację.

| Metry | Odcinek | Droga bezpieczna | Droga śmiała |
|---|---|---|---|
| 1,5–3,5 | Wejście | `Jug` | wspólne |
| 3,5–9 | **Rozjazd** | po prawej schody z klam, 16 chwytów | po lewej „filar" ze ściskaczy, 10 chwytów |
| 9–9,5 | półka | `Jug` | wspólna |
| 9,5–14,9 | **Chmura** | od klamy do klamy, zygzakiem, 16 chwytów | prosto w górę po krawądkach, oblakach i dziurkach, 10 chwytów |
| 14,9–15,3 | półka | `Jug` | wspólna |
| 15,3–19,4 | Most | `MiniJug`, `Side` | wspólny. To samo bujanie co na Zygzaku, ale 10 m wyżej |
| 19,4–19,8 | półka | `Jug` | wspólna |
| 19,8–25 | **Ostatnia decyzja** | łukiem w prawo po klamach, 14 chwytów | prosto pod przycisk po oblakach, dziurkach i małych krawądkach, 10 chwytów |

**O wyniku decyduje:** wybór drogi. Na każdym rozjeździe można zdecydować od nowa, więc jest osiem różnych przejść. **Dla kogo:** dla kogoś, kto zna już swoje mocne strony.

Sceneria zapory to osobna praca z [etapu 5](../plans/etap-5/5.6-silownia-swiatlo-efekty.md). Do tego czasu ściana może stać w siłowni.

## Od czego zacząć

| Krok | Praca | Dlaczego w tym miejscu |
|---|---|---|
| 1 | `Route` układa pojedyncze chwyty | bez tego nie powstanie żadna z trzech |
| 2 | **Zygzak** z samym trawersem, bez skrótu | najprostsza próba, czy koniec drabiny coś daje. Można nagrać i ocenić |
| 3 | druga droga na ścianie i skrót na Zygzaku | nowa rzecz w kodzie i w wirtualnym graczu, sprawdzana na jednym miejscu, a nie na trzech |
| 4 | **Trzy fale**, po upadku, linie i planszach trudnych (3.5–3.8) | bez odpadania nie widać, że ta ściana jest trudna |
| 5 | strojenie długości fal i półek | zmęczenie w grze jest mocniejsze niż w modelu, więc liczby wyjdą dopiero w Unity |
| 6 | **Zapora** | korzysta ze wszystkiego, co powstało wcześniej |

**Jak to się ma do planów:**

- [4.7](../plans/etap-4/4.7-dwie-sciany-testowe.md) opisuje ściany testowe „tempo" i „siła". Zygzak i Trzy fale pasują do nich prawie dokładnie, więc mogą być ich pierwszą wersją.
- [4.8](../plans/etap-4/4.8-dwie-docelowe-sciany.md) mówi o **dwóch** docelowych ścianach. Trzecia, Zapora, to zmiana planu.

## Co sprawdziliśmy

Układy zapisaliśmy w [uklady.py](uklady.py) i przeszliśmy je [modelem wspinacza](../analiza/README.md), który liczy zasięg, równowagę i zmęczenie. Bez Unity.

| Ściana i droga | Ruchy rąk / nóg | 0,6 s na ruch | 1 s na ruch | Najsłabsza ręka przy 1 s (1 = wypoczęta) |
|---|---|---|---|---|
| Zygzak, trawers | 50 / 66 | góra | góra | 0,92 |
| Zygzak, skrót | 46 / 66 | góra | góra | 0,87 |
| Trzy fale | 56 / 66 | góra | góra | 0,75, na fali 3 |
| Zapora, bezpiecznie | 66 / 66 | góra | góra | 0,93 |
| Zapora, śmiało | 50 / 66 | góra | góra | 0,84 |

- Dziś ściana ma 217 ruchów. Tu jest ich 112–132, bo chwytów dla rąk jest o połowę mniej na jedną drogę.
- **Gracz, który się waha** (2 s na ruch), też przechodzi każdy odcinek z osobna. Na fali 3 zostaje mu połowa sił.
- **Fala 2 męczy w modelu tyle co fala 1.** Jeśli ma być cięższa, trzeba dać więcej wąskich ściskaczy.
- **Śmiała droga na Zaporze jest szybsza o ok. 14 s,** ale męczy bardziej. Skrót na Zygzaku daje w modelu tylko 3 s, więc trzeba go jeszcze poprawić.
- **Usunęliśmy odcinek na samym tarciu.** To, czy gracz spadnie, zależało od drobnej zmiany kroku, a nie od jego decyzji. Dlatego tarcie (`Smear`) to jedyny
  z 14 chwytów, którego tu nie ma.
- **Zwykły chwyt boczny zrzucał gracza, który się wahał.** Przekręcony o 30° już nie, i taki jest w szkicu.

**Ile to potrwa?** 🔵 Szacunek z tempa dzisiejszej ściany, z postojami na półkach i bez upadków:

| | Człowiek (0,6 s na ruch) | Wolno (1 s) |
|---|---|---|
| Zygzak | ok. 2:40 | ok. 3:20 |
| Trzy fale | ok. 3:00 | ok. 3:45 |
| Zapora | ok. 3:00 | ok. 3:50 |

Wszystkie mieszczą się w 2–5 minutach.

## Czego jeszcze nie wiemy

- **Czy to samo przejdzie w Unity.** Model nie zna łokci, kolan i przenikania ciała, a zmęczenie w grze jest mocniejsze.
- **Mieszane drogi na Zaporze.** Sprawdziliśmy samą bezpieczną i samą śmiałą, bez sześciu pozostałych.
- **Czy ściany są dość trudne.** W modelu nikt nie odpada, więc nie wiemy, gdzie potknie się człowiek.
- **Ile naprawdę potrwa przejście.** Czasy wyżej to przeliczenie z dzisiejszej ściany, a nie pomiar.
- **Czy stopni nie jest za dużo.** Szkic daje je automatem, co 35 cm. Część mogą zastąpić chwyty po rękach.
- **Czy na podzielonym ekranie widać oba warianty rozjazdu.** Zapora zajmuje w bok 2 m chwytów.
- **Co bawi.** To pokaże dopiero próba na padzie.
