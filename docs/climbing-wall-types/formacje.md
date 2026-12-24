# Formacje: filar, zacięcie, komin i rysa

Miejsca, w których ściana się łamie albo pęka. Na siłowni robi się je z paneli i brył. Każda wymaga zupełnie innego ruchu niż płaska ściana.

**Pewność:** 🟢 przeczytane u źródła · 🟡 słabsze źródło lub streszczenie · 🔵 nasze obliczenie albo wniosek · 🔴 nie znaleźliśmy ([opis](README.md#jak-czytać-te-dokumenty))

## Czym są

```
  FILAR            ZACIĘCIE          KOMIN             RYSA
  róg na zewnątrz  róg do środka     dwie ściany       pęknięcie

      /\           \        /        |        |        |  ||  |
     /  \           \      /         |   O    |        |  ||  |
    /    \           \    /          |  /|\   |        |  ||  |
   / ściana\          \  /           | _/ \_  |        |  ||  |
  (z góry)          (z góry)         (z przodu)        (z przodu)
```

🔵 Występują na każdej ścianie, od baldów po zapory. Dlatego są osobno, a nie w dokumentach o przeznaczeniu.

## Wymiary

🔴 Typowych kątów ani szerokości w pewnym źródle nie znaleźliśmy. 🔵 Z samej budowy wynika, że komin musi być węższy niż długość nóg, a rysa pasować do dłoni albo palców.

## Chwyty, stopnie i ruchy

| Formacja | Jak się wspina | |
|---|---|---|
| **Filar** | jedna ręka ciągnie za krawędź, stopy pchają w drugą stronę, ciało ustawione skośnie. Pomaga pięta za rogiem | 🟢 [AR] |
| **Zacięcie** | nogi rozparte na dwóch ścianach albo ciągnięcie za krawędź w rogu | 🟡 [GL] |
| **Komin** | plecy na jednej ścianie, stopy lub kolana na drugiej. Szeroki pokonuje się w rozkroku | 🟢 [CH] |
| **Rysa** | palce, dłoń albo pięść klinuje się w szczelinie. Szerokość decyduje o technice | 🟡 [CR] |

## Czas, zmęczenie, odpadanie, asekuracja

- 🟢 **Filar** wybacza najmniej: gdy zawiedzie stopa albo ciało obróci się jak drzwi na zawiasach, zwykle kończy się odpadnięciem [AR].
- 🟢 **Komin** pokonuje się wolno i równo. Ześlizguje się ten, kto pcha w dół zamiast na boki [CH].
- 🔵 **Zacięcie** jest dobrym miejscem na odpoczynek, bo stojąc w rozkroku, można puścić obie ręce.
- 🟡 **Rysa** zdziera skórę, więc wspinacze owijają dłonie taśmą [CR].

## Co widzi widz

🔵 Wyraźną zmianę obrazka: człowiek wspina się nagle plecami do ściany albo w rozkroku. 🟢 Na zaporze Verzasca to właśnie wyciąg z rysą i kominem z brył zdecydował o wyniku
[G4] ([więcej](wysokie-sciany.md)).

## Dla naszej gry

**Faza 2, wszystkie cztery.** Dzisiejsza fizyka zna jedną płaską ścianę.

| Formacja | Które z naszych chwytów | Czego brakuje |
|---|---|---|
| Filar | `Side`, `PinchWide`, `PinchNarrow` na krawędzi | ściany z kilku płaszczyzn ([8.3](../plans/etap-8/8.3-sciana-z-kilku-plaszczyzn.md)) i zahaczenia piętą |
| Zacięcie | `Smear` i oba stopnie po dwóch stronach rogu | ściany z kilku płaszczyzn |
| Komin | `Smear` na obu ścianach | dwóch ścian naprzeciw siebie i tarcia co najmniej 0,8 (dziś 0,7). Solver go liczy, ale da się w nim tylko stać. Plan 8.3 proponuje go pominąć |
| Rysa | żaden | nowego rodzaju chwytu: klinowania dłoni ([8.5](../plans/etap-8/8.5-reszta-chwytow.md)) |

**Pomysły:**

1. **Już dziś, w pionie: „filar" z chwytów.** Pionowa kolumna chwytów `Side` w jednej linii, a stopnie po jednej stronie. Ten sam ruch co na filarze, bez łamania ściany.
2. **Faza 2: zacięcie jako miejsce odpoczynku.** Róg w połowie trasy, w którym można stanąć w rozkroku i dać rękom odetchnąć.
3. **Tylko wygląd:** namalowany albo wypukły róg na brzegu ściany, poza zasięgiem. Ściana przestaje być płytą, a fizyka się nie zmienia.

## Źródła

[AR]: https://rockrun.com/blogs/the-flash-rock-run-blog/technique-tips-article-3-aretes-training-and-skills
[CH]: https://www.climbing.com/skills/learn-this-conquer-chimneys-with-tips-from-rob-pizem/?scope=anon
[GL]: https://en.wikipedia.org/wiki/Glossary_of_climbing_terms
[CR]: https://en.wikipedia.org/wiki/Crack_climbing
[G4]: https://gripped.com/indoor-climbing/jakob-schubert-and-jessy-pilz-win-multi-pitch-speed-comp/

- [AR] Rock+Run, technika na filarach
- [CH] Climbing Magazine, technika w kominach
- [GL] Wikipedia, słownik wspinaczkowy (hasło o zacięciu znane ze streszczenia)
- [CR] Wikipedia, *Crack climbing*
- [G4] Gripped, wyścig na zaporze Verzasca 2024
