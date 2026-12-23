# Katalog chwytów

Każdy chwyt w grze ma tu kartę: jak wygląda, jak się go łapie, jakie ma liczby i jak wypadł w próbach. Chwyt bez karty nie wchodzi do gry.

**Zakres** (decyzja właściciela z 2026-12-23): wszystkie chwyty siłowniane. Rysy, bryły i zahaczanie piętą zostają w fazie 2
([8.5](../../plans/etap-8/8.5-reszta-chwytow.md)).

## Wszystkie chwyty

To jedyna tabela z liczbami w dokumentacji. Test porównuje ją z grą (`HoldCatalog`) i z modelem w Pythonie (`modele/chwyty.py`).
Dziś to osiem typów. Kolejne mają już karty i wchodzą do gry grupa po grupie: [zatwierdzona lista](../../plans/etap-4/4.1-research-chwytow.md#lista-chwytów).

| Kod | Nazwa | Grupa | Dla | Kierunek | Tarcie | Siła | Skąd siła | Karta |
|---|---|---|---|---|---|---|---|---|
| `Jug` | klama | 1 | ręka | (0, 1, −0,5) | 0,9 | 1,0 | szacunek | [karta](klama.md) |
| `MiniJug` | miniklama | 1 | ręka | (0, 1, −0,3) | 0,75 | 0,9 | szacunek | [karta](miniklama.md) |
| `Edge` | krawądka 20 mm | 1 | ręka | (0, 1, −0,2) | 0,6 | 0,74 | **pomiar** (Giles 2019) | [karta](krawadka-20mm.md) |
| `SmallEdge` | mała krawądka | 1 | ręka | (0, 1, −0,2) | 0,5 | 0,6 | **pomiar** proporcji (Amca 2015) | [karta](mala-krawadka.md) |
| `Side` | boczny | 2 | ręka | (1, 0, −0,3) | 0,6 | 0,7 | szacunek | [karta](boczny.md) |
| `Foothold` | stopień | 3 | stopa | (0, 1, 0,5) | 0,8 | 1,5 | dobrana do rozkładu ręce–nogi | [karta](duzy-stopien.md) |
| `Smear` | tarcie o ścianę | 3 | stopa | (0, 0, 1) | 0,7 | 0,8 | szacunek | [karta](tarcie.md) |
| `Sloper` | oblak | 4 | ręka | (0, 0,82, 0,57) | 1,0 | 0,6 | szacunek | [karta](oblak-stromy.md) |

Kierunek liczymy względem ściany: x w prawo, y w górę, z do gracza. Boczny po obrocie o 180° oddaje w lewo.
Grupy to kolejność prac: 1 klamy i krawądki, 2 kierunki, 3 stopy, 4 oblaki.

**Te same chwyty po obrocie.** Nie są osobnymi typami i nie mają własnych liczb. Mają jednak własne plansze i próby, bo ręka łapie je inaczej.

| Plansza | Nazwa | Co to jest | Karta |
|---|---|---|---|
| `Gaston` | odwrotny boczny | `Side` obrócony o 180° | [karta](odwrotny-boczny.md) |
| `JugUndercling` | podchwyt z klamy | `Jug` obrócona o 180° | [karta](podchwyt.md) |
| `EdgeUndercling` | podchwyt z krawądki | `Edge` obrócona o 180° | [karta](podchwyt.md) |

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

Scena `HoldLab` ma po jednej pionowej planszy na chwyt i na każdy obrót z tabeli wyżej, razem 11: prosto w górę, chwyt przekręcony, para z klamą,
para z małą krawądką, a na chwytach dla dwóch rąk jeszcze dwa pojedyncze chwyty na środku. Plansze buduje `HoldLab` prosto z `HoldCatalog`,
więc nowy chwyt dostaje planszę i cały zestaw prób bez pisania kodu. Próby są w `HoldLabTests`, a ustawienie dłoni sprawdza `GripTests`:

| Próba | Warunek |
|---|---|
| Przejście w trzech tempach | góra |
| Zdrowa sylwetka | staw najwyżej 5 cm na krok, najwyżej 1 przerzut łokcia, łokieć poza ścianą i tułowiem, nadgarstek do 80° (tyle zgina człowiek) |
| Obrót co 45° | najlepszy, gdy oddaje w górę, najgorszy do góry nogami |
| Ręka w każdym obrocie | łokieć poza ścianą i tułowiem, nadgarstek do 80° |
| Trudność na jednej ręce | w grupie rośnie z każdym chwytem: w pionie o co najmniej 10%, w 20° o co najmniej 5% |
| Postój | bez ruchu i bez drżenia |
| Zły chwyt | obraz wini rękę, a nie stopy. Klama i miniklama trzymają nawet odwrócone, więc nie winią nikogo |
| Dwie ręce na jednym chwycie | tylko tam, gdzie karta mówi „tak": zmiana rąk się udaje, łokcie się nie spotykają |
| Boczny, odwrotny boczny, podchwyt | nadgarstek z właściwej strony, łokieć wyżej przy odwrotnym, podchwyt najlżejszy przy brzuchu |
| Komplet | karta i kształt istnieją, a liczby w karcie są takie jak w grze |

Chwyt, który jeszcze nie przechodzi, jest na liście `Unfinished` z numerem grupy, w której się nim zajmiemy. Test pilnuje, żeby z niej zniknął.
Wynik ponad 100% granicy w karcie znaczy, że w tym miejscu postać odpada.

## Co opisuje chwyt

- **Kierunek:** w którą stronę chwyt oddaje siłę. Obrót chwytu na ścianie obraca też kierunek, więc podchwyt to zwykle ta sama krawądka do góry nogami.
- **Tarcie:** jak daleko od tego kierunku wolno ciągnąć.
- **Siła:** ile najwyżej utrzyma, w ciężarach ciała.
- **Dwie ręce:** czy mieszczą się obok siebie. Każda bierze wtedy swoją połowę i ma pełną siłę chwytu, bo siła to granica jednej dłoni.

Trudność ma wynikać z tych liczb i z obrotu, a nie z osobnych reguł w kodzie. Większy chwyt to osobny typ, nigdy przeskalowany.

**Trudność w kartach** to procent granicy chwytu, który zużywa jedna ręka, gdy druga puszcza, w przewieszeniu 20° i na dobrych stopniach.
Ciało szuka przy tym najlepszego miejsca, więc chwyt jest trudny dopiero wtedy, gdy żadne ustawienie nie pomaga.
