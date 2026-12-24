# Katalog chwytów

Każdy chwyt w grze ma tu kartę: jak wygląda, jak się go łapie, jakie ma liczby i jak wypadł w próbach. Chwyt bez karty nie wchodzi do gry.

**Zakres** (decyzja właściciela z 2026-12-23): wszystkie chwyty siłowniane. Rysy, bryły i zahaczanie piętą zostają w fazie 2
([8.5](../../plans/etap-8/8.5-reszta-chwytow.md)).

## Wszystkie chwyty

To jedyna tabela z liczbami w dokumentacji. Test porównuje ją z grą (`HoldCatalog`) i z modelem w Pythonie (`modele/chwyty.py`).
To czternaście typów, czyli cała [zatwierdzona lista](../../plans/etap-4/4.1-research-chwytow.md#lista-chwytów).

| Kod | Nazwa | Grupa | Kierunek | Tarcie | Siła dłoni | Siła stopy | Skąd siła | Karta |
|---|---|---|---|---|---|---|---|---|
| `Jug` | klama | 1 | (0, 1, −0,5) | 0,9 | 1,0 | 1,5 | szacunek | [karta](klama.md) |
| `MiniJug` | miniklama | 1 | (0, 1, −0,3) | 0,75 | 0,9 | 1,2 | szacunek | [karta](miniklama.md) |
| `Edge` | krawądka 20 mm | 1 | (0, 1, −0,2) | 0,6 | 0,74 | 1,0 | **pomiar** (Giles 2019) | [karta](krawadka-20mm.md) |
| `SmallEdge` | mała krawądka | 1 | (0, 1, −0,2) | 0,5 | 0,6 | 0,8 | **pomiar** proporcji (Amca 2015) | [karta](mala-krawadka.md) |
| `SloperEasy` | oblak łagodny | 4 | (0, 0,94, 0,34) | 1,2 | 0,9 | 1,2 | szacunek, tarcie w zakresie pomiarów (Clarke 2024) | [karta](oblak-lagodny.md) |
| `Sloper` | oblak stromy | 4 | (0, 0,82, 0,57) | 1,2 | 0,7 | 0,8 | szacunek, tarcie w zakresie pomiarów (Clarke 2024) | [karta](oblak-stromy.md) |
| `Pocket3` | dziurka na trzy palce | 5 | (0, 1, −0,3) | 0,6 | 0,65 | 0,8 | **pomiar** proporcji (González-Martín 2025) | [karta](dziurka-trzy-palce.md) |
| `Pocket2` | dziurka na dwa palce | 5 | (0, 1, −0,3) | 0,5 | 0,46 | 0,6 | szacunek z udziału palców | [karta](dziurka-dwa-palce.md) |
| `PinchWide` | ściskacz szeroki | 6 | (0, 1, 0) | 0,9 | 0,87 | 0,8 | **pomiar** proporcji (Hao 2025) | [karta](sciskacz-szeroki.md) |
| `PinchNarrow` | ściskacz wąski | 6 | (0, 1, 0) | 0,9 | 0,62 | 0,6 | **pomiar** proporcji (Hao 2025) | [karta](sciskacz-waski.md) |
| `Side` | boczny | 2 | (1, 0, −0,3) | 0,6 | 0,7 | 0,8 | szacunek | [karta](boczny.md) |
| `Foothold` | stopień | 3 | (0, 1, 0,5) | 0,8 | – | 1,5 | dobrana do rozkładu ręce–nogi | [karta](duzy-stopien.md) |
| `SmallFoothold` | mały stopień | 3 | (0, 1, 0,25) | 0,7 | – | 1,0 | szacunek | [karta](maly-stopien.md) |
| `Smear` | tarcie o ścianę | 3 | (0, 0, 1) | 0,7 | – | 0,8 | szacunek | [karta](tarcie.md) |

Kierunek liczymy względem ściany: x w prawo, y w górę, z do gracza. Boczny po obrocie o 180° oddaje w lewo.
**Ściskacz nie ma góry ani dołu,** więc po obrocie o 180° jest tym samym chwytem (`Squeezed`).
Grupy to kolejność prac: 1 klamy i krawądki, 2 kierunki, 3 stopy, 4 oblaki, 5 dziurki, 6 ściskacze.

**Te same chwyty w innej roli:** obrócone albo pod stopą. Nie są osobnymi typami i nie mają własnych liczb. Mają jednak własne plansze i próby,
bo łapie się je inaczej.

| Plansza | Nazwa | Co to jest | Karta |
|---|---|---|---|
| `Gaston` | odwrotny boczny | `Side` obrócony o 180° | [karta](odwrotny-boczny.md) |
| `JugUndercling` | podchwyt z klamy | `Jug` obrócona o 180° | [karta](podchwyt.md) |
| `EdgeUndercling` | podchwyt z krawądki | `Edge` obrócona o 180° | [karta](podchwyt.md) |
| `JugStep` | stopa na klamie | na każdej `Jug` staje potem stopa | [karta](stopa-na-chwycie.md) |
| `EdgeStep` | stopa na krawądce | na każdej `Edge` staje potem stopa | [karta](stopa-na-chwycie.md) |

## Jak dodać chwyt

1. Karta z [szablonu](szablon.md): wygląd, sposób łapania, liczby ze źródłem ([badania](badania.md)).
2. Wiersz w `docs/analiza/modele/chwyty.py`. Trudność na tle innych pokaże `python Tools/dev/hold_difficulty.py`.
3. Nazwa w `HoldKind` i wiersz w `HoldCatalog.All`.
4. Kształt i kolor w `Assets/Editor/HoldPrefabs.cs`, potem menu *Climbing → Rebuild …*.
5. Wiersz w tabeli wyżej.
6. `bash Tools/dev/test.sh Holds`, potem `python Tools/dev/hold_cards.py <data>`: próby i ich wyniki w karcie. Na koniec nagranie
   grupy (`bash Tools/dev/play.sh RecordRun Lab`) do oceny właściciela.

Testy z grupy `Holds` pokażą, czego brakuje. Bez kształtu nie zbuduje się scena.

Chwyt, który jest tylko obrotem innego, dopisz do `HoldLab.Uses` i do tabeli obrotów wyżej. Dostanie planszę i próby bez zmian w `HoldCatalog`.

## Laboratorium

Scena `HoldLab` ma po jednej pionowej planszy na chwyt i na każdy wiersz z tabeli „Te same chwyty w innej roli", razem 19: prosto w górę, chwyt
przekręcony, para z klamą, para z małą krawądką, a na chwytach dla dwóch rąk jeszcze dwa pojedyncze chwyty na środku. Stopa na chwycie po ręce
ma prostą drabinkę: na każdym chwycie staje najpierw ręka, a cztery rzędy później stopa. Plansze buduje `HoldLab` prosto z `HoldCatalog`,
więc nowy chwyt dostaje planszę i cały zestaw prób bez pisania kodu. Próby są w `HoldLabTests`, a ustawienie dłoni i stopy sprawdzają `GripTests`,
`SloperTests`, `PocketTests`, `PinchTests` i `FootTests`:

| Próba | Warunek |
|---|---|
| Przejście w trzech tempach | góra |
| Zdrowa sylwetka | staw najwyżej 5 cm na krok, bez przerzutów łokcia (stromy oblak: najwyżej 1), łokieć poza ścianą i tułowiem, nadgarstek do 80° (tyle zgina człowiek) |
| Obrót co 45° | najlepszy, gdy oddaje w górę, najgorszy do góry nogami. Ściskacz do góry nogami trzyma tak samo |
| Ręka w każdym obrocie | łokieć poza ścianą i tułowiem, nadgarstek do 80° |
| Trudność na jednej ręce | w grupie rośnie z każdym chwytem: w pionie o co najmniej 10%, w 20° o co najmniej 5%. Przy stopniach ręka trzyma klamę, a zmienia się stopień |
| Postój | bez ruchu i bez drżenia |
| Zły chwyt | obraz wini rękę, a nie stopy. Klama, miniklama i ściskacze trzymają nawet odwrócone, więc nie winią nikogo |
| Zły stopień | odwrócony stopień: obraz wini stopę, a nie rękę, choć stopa nie niesie wtedy ciężaru |
| Stopa na chwycie po ręce | na klamie jak na dużym stopniu, na krawądce jak na małym. Dopiero, gdy ręka puści |
| Dwie ręce na jednym chwycie | tylko tam, gdzie karta mówi „tak": zmiana rąk się udaje, łokcie się nie spotykają |
| Oblaki | cała dłoń leży na powierzchni. W 20° jedną ręką da się utrzymać tylko na łagodnym |
| Dziurki | trzy palce prawie jak krawądka 20 mm, dwa trudniejsze od małej krawądki. Otwór mieści tyle palców, ile mówi nazwa |
| Ściskacze | po obrocie o 180° ten sam chwyt, najgorszy leżący na boku. Szeroki między miniklamą a krawądką, wąski trudniejszy od krawądki. Dłoń bierze klocek od przodu |
| Boczny, odwrotny boczny, podchwyt | nadgarstek z właściwej strony, łokieć wyżej przy odwrotnym, podchwyt najlżejszy przy brzuchu |
| Komplet | karta i kształt istnieją, a liczby w karcie są takie jak w grze |

Wynik ponad 100% granicy w karcie znaczy, że w tym miejscu postać odpada.

## Co opisuje chwyt

- **Kierunek:** w którą stronę chwyt oddaje siłę. Obrót chwytu na ścianie obraca też kierunek, więc podchwyt to zwykle ta sama krawądka do góry nogami.
- **Tarcie:** jak daleko od tego kierunku wolno ciągnąć.
- **Siła:** ile najwyżej utrzyma, w ciężarach ciała.
- **Ściskany** (`Squeezed`): klocek trzymany między kciukiem a palcami. Nie ma góry ani dołu, więc obrót o 180° niczego nie zmienia.
- **Dwie ręce:** czy mieszczą się obok siebie. Każda bierze wtedy swoją połowę i ma pełną siłę chwytu, bo siła to granica jednej dłoni.

Trudność ma wynikać z tych liczb i z obrotu, a nie z osobnych reguł w kodzie. Większy chwyt to osobny typ, nigdy przeskalowany.

**Trudność w kartach** to procent granicy chwytu, który zużywa jedna ręka, gdy druga puszcza, w przewieszeniu 20° i na dobrych stopniach.
Ciało szuka przy tym najlepszego miejsca, więc chwyt jest trudny dopiero wtedy, gdy żadne ustawienie nie pomaga.
