# Katalog chwytów

Każdy chwyt w grze ma tu kartę: jak wygląda, jak się go łapie, jakie ma liczby i jak wypadł w próbach. Chwyt bez karty nie wchodzi do gry.

**Zakres** (decyzja właściciela z 2026-12-23): wszystkie chwyty siłowniane. Rysy, bryły i zahaczanie piętą zostają w fazie 2
([8.5](../../plans/etap-8/8.5-reszta-chwytow.md)).

## Co już jest

Siedem typów startowych, używanych na planszach i na głównej ścianie. Karty powstaną w [4.1](../../plans/etap-4/4.1-research-chwytow.md).
Liczby są w [dokumencie 02](../../analiza/02-fizyka-w-naszej-grze.md), sekcja 4. Zmierzona jest tylko krawądka 20 mm, reszta to szacunki.

| Kod | Nazwa | Dla | Karta |
|---|---|---|---|
| `Jug` | klama | ręka | – |
| `Edge` | krawądka 20 mm | ręka | – |
| `SmallEdge` | mała krawądka | ręka | – |
| `Sloper` | oblak | ręka | – |
| `Side` | boczny | ręka | – |
| `Foothold` | stopień | stopa | – |
| `Smear` | tarcie o ścianę | stopa | – |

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
