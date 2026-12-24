# Ściany systemowe (MoonBoard, Kilter i podobne)

Jedna przewieszona tablica z tym samym układem chwytów na całym świecie. Drogę wybiera się w aplikacji, a lampki pokazują, których chwytów użyć.

**Pewność:** 🟢 przeczytane u źródła · 🟡 słabsze źródło lub streszczenie · 🔵 nasze obliczenie albo wniosek · 🔴 nie znaleźliśmy ([opis](README.md#jak-czytać-te-dokumenty))

## Czym jest

- 🟢 MoonBoard wymyślił Ben Moon w 2005 r. Dziś ma ponad 221 tysięcy zapisanych problemów i ponad 100 tysięcy użytkowników [MB].
- 🟢 Kilter Board działa tak samo: ponad 160 tysięcy dróg w aplikacji i podświetlane chwyty [KB].
- 🔵 Sens jest prosty: ktoś w Tokio i ktoś w Krakowie próbują dokładnie tego samego i mogą się porównać. **To pomysł bliski naszemu: jedna ściana, wielu graczy.**

## Wymiary

| | MoonBoard | Kilter 12×12 | |
|---|---|---|---|
| Wysokość × szerokość | 3,17 × 2,44 m | 3,66 × 3,66 m, pod spodem pas na stopy | 🟢 [MW][KS] |
| Nachylenie | 40° albo 25° | regulowane, wg producenta 0–70° | 🟢 [MW] / 🟡 [KG] |
| Chwyty | prawie 200 | 323 dla rąk i 153 dla stóp | 🟡 [CW] / 🟢 [KS] |
| Trudność | od 5+ do 8b+ | – | 🟢 [MW] |

🔵 Gęstość to ok. 26 chwytów na m² (MoonBoard) i ok. 35 (Kilter). Nasza ściana ma ok. 3. Na tablicy używa się jednak naraz tylko kilku chwytów, reszta czeka na inną drogę.

## Chwyty, stopnie i ruchy

- 🔵 Małe krawądki, ściskacze i oblaki, prawie bez klam. Stopnie są malutkie albo są nimi chwyty dla rąk.
- 🔵 Typowe ruchy: długi sięg na jednej ręce, mocny brzuch, stopy, które chcą odjechać od ściany.
- 🟡 Chwyty siedzą w równej siatce, na zwykłych tablicach co ok. 20 cm [SW].

## Czas, zmęczenie, odpadanie, asekuracja

🔵 Jedna próba to kilka lub kilkanaście sekund i bliżej jej do baldów: krótko, mocno, spadasz na materac. Męczą się palce i brzuch. 🔴 Pomiaru czasu nie znaleźliśmy.

## Co widzi widz

🔵 Z bliska gęstą tablicę, w której nie widać nic, dopóki nie zapalą się lampki. Wtedy czyta się ją od razu. **Podświetlenie robi z chaosu drogę.**

## Dla naszej gry

Sama tablica nie pasuje: mocne przewieszenie i 3 m wysokości. Pasują dwa pomysły: **jeden wspólny układ dla wszystkich** i **światło, które pokazuje drogę**.

| | |
|---|---|
| Chwyty | `SmallEdge`, `Edge`, `PinchNarrow`, `Sloper`, stopa na chwycie po ręce |
| Fizyka już umie | te chwyty w pionie, stopę na chwycie |
| Faza 2 | nachylenie 25–40° ([8.2](../plans/etap-8/8.2-przewieszenia.md)) |

**Pomysły:**

1. **Gęsta tablica w pionie.** 2–3 m ściany z regularną siatką małych chwytów. Każdy układa własną drogę, a najlepsza nie jest oczywista.
2. **Świecące chwyty.** Na jednym odcinku podświetlone są chwyty krótszej, trudniejszej drogi. Świecą od początku i dla obu graczy tak samo, bez losowania.

## Źródła

[MB]: https://eu.moonclimbing.com/what-is-moonboard
[MW]: https://eu.moonclimbing.com/choose-your-moonboard
[CW]: https://en.wikipedia.org/wiki/Campus_board
[KB]: https://settercloset.com/pages/about-the-kilter-board
[KS]: https://settercloset.com/pages/kb-board-sizes
[KG]: https://kiltergrips.com/products/kilter-board-original-layout
[SW]: https://www.sportrock.com/post/what-is-a-spray-wall-for

- [MB], [MW] Moon Climbing, producent MoonBoard
- [CW] Wikipedia, *Campus board*, część o tablicach
- [KB], [KS] Setter Closet, sprzedawca Kilter Board
- [KG] Producent Kilter (znane ze streszczenia, strona się nie otworzyła)
- [SW] Sportrock, o spray wallu i siatce 8 × 8 cali (znane ze streszczenia)
