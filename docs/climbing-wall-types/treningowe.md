# Ściany i przyrządy treningowe

Sprzęt do robienia siły, a nie do wspinania w górę: campus, chwytotablica i ruchoma ściana, czyli bieżnia wspinaczkowa.

**Pewność:** 🟢 przeczytane u źródła · 🟡 słabsze źródło lub streszczenie · 🔵 nasze obliczenie albo wniosek · 🔴 nie znaleźliśmy ([opis](README.md#jak-czytać-te-dokumenty))

## Czym są

| Przyrząd | Co to | |
|---|---|---|
| **Campus** | przewieszona tablica z listewkami. Wchodzi się samymi rękami, nogi wiszą | 🟡 wymyślił ją Wolfgang Güllich w 1988 r. [CW] |
| **Chwytotablica** | deska z krawądkami i dziurkami nad drzwiami. Wisi się na palcach | 🔵 |
| **Bieżnia wspinaczkowa** | ściana, która sama jedzie w dół, z regulowanym kątem | 🟢 używają jej w badaniach [CA] |

[Ściany systemowe](sciany-systemowe.md) i [spray wall](spray-wall.md) też służą do treningu, ale mają własne dokumenty, bo wspina się na nich normalnie.

## Wymiary

| | Wartość | |
|---|---|---|
| Campus, nachylenie | 13°, tak jak oryginał Güllicha | 🟢 [MC] |
| Campus, listewki | 18, 23 albo 29 mm głębokości, 50 cm szerokości | 🟢 [MC] |
| Campus, odstępy | co 22 cm (układ Moon) albo gęściej, co ok. 10 cm (układ Metolius) | 🟢 [RT] |
| Bieżnia w badaniu | od 6° połogu do 45° przewieszenia, 9 m na minutę | 🟢 [CA] |

## Chwyty, stopnie i ruchy

🔵 Same krawądki, zawsze takie same i równo rozstawione. Na campusie wchodzi się ręka za ręką, co jeden, dwa albo trzy szczeble. Stopni nie ma wcale.

## Czas, zmęczenie, odpadanie, asekuracja

- 🟢 Bieżnia przy 25–45° przewieszenia: wspinacze wytrzymali średnio **118 s**. Przy 0–18°: **808 s** [CA].
- 🟢 Typowy wis na palcach to 7 s pracy i 3 s przerwy, powtarzane do zmęczenia ([nasza analiza](../analiza/03-biomechanika.md#3-zmęczenie-siła-krytyczna)).
- 🔵 Odpada się, gdy palce się otworzą. Spada się na nogi z niskiej wysokości.

## Co widzi widz

🔵 Campus jest widowiskowy przez chwilę, bo wygląda jak supermoc. Poza tym to ćwiczenia: powtarzalne i bez historii. Bieżnia jest ciekawsza jako pomysł, bo nigdy się nie kończy.

## Dla naszej gry

Do głównego trybu **nie pasują**: równe szczeble to dokładnie ta drabina, od której chcemy odejść. Przydadzą się gdzie indziej: do nauki gry i do rozgrzewki.

| | |
|---|---|
| Chwyty | `Edge`, `SmallEdge`, `Pocket3`, `Pocket2` |
| Fizyka już umie | bezbłędny postój i pomiar siły każdego chwytu ([laboratorium](../development/chwyty/README.md#laboratorium)) |
| Nie da się dziś | wspinania bez nóg. Nawet klama ze stopami na tarciu kończy się utratą równowagi po 4,7 s na jednej ręce ([pomiar](../development/physics/zmeczenie.md#co-męczy)) |

**Pomysły:**

1. **Szczeble na finiszu.** 2 m równych krawądek pod samym przyciskiem, z dobrymi stopniami. Czysty sprint, bez szukania chwytów.
2. **Ekran nauki gry.** Niska ścianka treningowa z jednym chwytem każdego typu, żeby poznać je przed wyścigiem ([6.6](../plans/etap-6/6.6-nauka-i-czytelnosc.md)).

## Źródła

[CW]: https://en.wikipedia.org/wiki/Campus_board
[MC]: https://moonclimbing.com/campus-rung.html
[RT]: https://rockclimberstrainingmanual.com/2014/01/01/comparing-campus-board-configurations/
[CA]: https://eprints.glos.ac.uk/10456/9/10456%20Fryer%20%282022%29%20The%20estimation%20of%20critical%20angle.pdf

- [CW] Wikipedia, *Campus board*
- [MC] Moon Climbing, listewki do campusa
- [RT] Rock Climber's Training Manual 2014, porównanie układów
- [CA] Baláš i in. 2022, próg nachylenia, 27 wspinaczy
