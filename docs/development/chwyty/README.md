# Katalog chwytów

Każdy chwyt w grze ma tu kartę: jak wygląda, jak się go łapie, jakie ma liczby i jak wypadł w próbach. Chwyt bez karty nie wchodzi do gry.

**Zakres** (decyzja właściciela z 2026-12-23): wszystkie chwyty siłowniane. Rysy, bryły i zahaczanie piętą zostają w fazie 2
([8.5](../../plans/etap-8/8.5-reszta-chwytow.md)).

## Wszystkie chwyty

To jedyna tabela z liczbami w dokumentacji. Test porównuje ją z grą (`HoldCatalog`) i z modelem w Pythonie (`modele/chwyty.py`).
Dziś to siedem typów startowych. Siedem kolejnych ma już karty i czeka na decyzję właściciela: [lista w planie 4.1](../../plans/etap-4/4.1-research-chwytow.md#propozycja-listy).

| Kod | Nazwa | Grupa | Dla | Kierunek | Tarcie | Siła | Skąd siła | Karta |
|---|---|---|---|---|---|---|---|---|
| `Jug` | klama | 1 | ręka | (0, 1, −0,5) | 0,9 | 1,0 | szacunek | [karta](klama.md) |
| `Edge` | krawądka 20 mm | 1 | ręka | (0, 1, −0,2) | 0,6 | 0,74 | **pomiar** (Giles 2019) | [karta](krawadka-20mm.md) |
| `SmallEdge` | mała krawądka | 1 | ręka | (0, 1, −0,2) | 0,45 | 0,45 | szacunek | [karta](mala-krawadka.md) |
| `Side` | boczny | 2 | ręka | (1, 0, −0,3) | 0,6 | 0,7 | szacunek | [karta](boczny.md) |
| `Foothold` | stopień | 3 | stopa | (0, 1, 0,5) | 0,8 | 1,5 | dobrana do rozkładu ręce–nogi | [karta](duzy-stopien.md) |
| `Smear` | tarcie o ścianę | 3 | stopa | (0, 0, 1) | 0,7 | 0,8 | szacunek | [karta](tarcie.md) |
| `Sloper` | oblak | 4 | ręka | (0, 0,82, 0,57) | 1,0 | 0,6 | szacunek | [karta](oblak-stromy.md) |

Kierunek liczymy względem ściany: x w prawo, y w górę, z do gracza. Boczny po obrocie o 180° oddaje w lewo.
Grupy to kolejność prac: 1 klamy i krawądki, 2 kierunki, 3 stopy, 4 oblaki.

## Jak dodać chwyt

1. Karta z [szablonu](szablon.md): wygląd, sposób łapania, liczby ze źródłem ([badania](badania.md)).
2. Wiersz w `docs/analiza/modele/chwyty.py`. Trudność na tle innych pokaże `python Tools/dev/hold_difficulty.py`.
3. Nazwa w `HoldKind` i wiersz w `HoldCatalog.All`.
4. Kształt i kolor w `Assets/Editor/HoldPrefabs.cs`, potem menu *Climbing → Rebuild …*.
5. Wiersz w tabeli wyżej.
6. Próby z [4.5](../../plans/etap-4/4.5-poligon-chwytow.md), wyniki i zdjęcie do karty, nagranie grupy do oceny właściciela.

Testy z grupy `Holds` pokażą, czego brakuje. Bez kształtu nie zbuduje się scena.

## Co opisuje chwyt

- **Kierunek:** w którą stronę chwyt oddaje siłę. Obrót chwytu na ścianie obraca też kierunek, więc podchwyt to zwykle ta sama krawądka do góry nogami.
- **Tarcie:** jak daleko od tego kierunku wolno ciągnąć.
- **Siła:** ile najwyżej utrzyma, w ciężarach ciała.

Trudność ma wynikać z tych liczb i z obrotu, a nie z osobnych reguł w kodzie. Większy chwyt to osobny typ, nigdy przeskalowany.

**Trudność w kartach** to procent granicy chwytu, który zużywa jedna ręka, gdy druga puszcza, w przewieszeniu 20° i na dobrych stopniach.
Ciało szuka przy tym najlepszego miejsca, więc chwyt jest trudny dopiero wtedy, gdy żadne ustawienie nie pomaga.
