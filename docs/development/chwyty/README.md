# Katalog chwytów

Każdy chwyt w grze ma tu kartę: jak wygląda, jak się go łapie, jakie ma liczby i jak wypadł w próbach. Chwyt bez karty nie wchodzi do gry.

**Zakres** (decyzja właściciela z 2026-12-23): wszystkie chwyty siłowniane. Rysy, bryły i zahaczanie piętą zostają w fazie 2
([8.5](../../plans/etap-8/8.5-reszta-chwytow.md)).

## Wszystkie chwyty

To jedyna tabela z liczbami w dokumentacji. Test porównuje ją z grą (`HoldCatalog`) i z modelem w Pythonie (`modele/chwyty.py`).
Dziś to siedem typów startowych, a karty powstaną w [4.1](../../plans/etap-4/4.1-research-chwytow.md).

| Kod | Nazwa | Grupa | Dla | Kierunek | Tarcie | Siła | Skąd siła | Karta |
|---|---|---|---|---|---|---|---|---|
| `Jug` | klama | 1 | ręka | (0, 1, −0,5) | 0,9 | 1,0 | szacunek | – |
| `Edge` | krawądka 20 mm | 1 | ręka | (0, 1, −0,2) | 0,6 | 0,74 | **pomiar** (Giles 2019) | – |
| `SmallEdge` | mała krawądka | 1 | ręka | (0, 1, −0,2) | 0,45 | 0,45 | szacunek | – |
| `Side` | boczny | 2 | ręka | (1, 0, −0,3) | 0,6 | 0,7 | szacunek | – |
| `Foothold` | stopień | 3 | stopa | (0, 1, 0,5) | 0,8 | 1,5 | dobrana do rozkładu ręce–nogi | – |
| `Smear` | tarcie o ścianę | 3 | stopa | (0, 0, 1) | 0,7 | 0,8 | szacunek | – |
| `Sloper` | oblak | 4 | ręka | (0, 0,82, 0,57) | 1,0 | 0,6 | szacunek | – |

Kierunek liczymy względem ściany: x w prawo, y w górę, z do gracza. Boczny po obrocie o 180° oddaje w lewo.
Grupy to kolejność prac: 1 klamy i krawądki, 2 kierunki, 3 stopy, 4 oblaki.

## Jak dodać chwyt

1. Wiersz w `docs/analiza/modele/chwyty.py` i próba w modelu.
2. Nazwa w `HoldKind` i wiersz w `HoldCatalog.All`.
3. Kształt i kolor w `Assets/Editor/HoldPrefabs.cs`, potem menu *Climbing → Rebuild …*.
4. Wiersz w tabeli wyżej i karta według [szablonu](szablon.md).

Testy z grupy `Holds` pokażą, czego brakuje. Bez kształtu nie zbuduje się scena.

## Co opisuje chwyt

- **Kierunek:** w którą stronę chwyt oddaje siłę. Obrót chwytu na ścianie obraca też kierunek, więc podchwyt to zwykle ta sama krawądka do góry nogami.
- **Tarcie:** jak daleko od tego kierunku wolno ciągnąć.
- **Siła:** ile najwyżej utrzyma, w ciężarach ciała.

Trudność ma wynikać z tych liczb i z obrotu, a nie z osobnych reguł w kodzie. Większy chwyt to osobny typ, nigdy przeskalowany.

## Nowy chwyt

1. Karta z [szablonu](szablon.md): wygląd, sposób łapania, liczby ze źródłem.
2. Liczby w Pythonie, potem w C#. Dziś są w kilku miejscach, zbiera je [2.12](../../plans/etap-2/2.12-testy-i-tabela-chwytow.md).
3. Kształt w `Assets/Editor/HoldPrefabs.cs`.
4. Próby z [4.5](../../plans/etap-4/4.5-poligon-chwytow.md), wyniki i zdjęcie do karty.
5. Nagranie grupy do oceny właściciela.
