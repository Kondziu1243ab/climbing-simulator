# Podchwyt (undercling)

**Kod:** `Jug` albo `Edge` obrócone o 180°, plansze `JugUndercling` i `EdgeUndercling` · **Grupa:** 2 · **Dla:** ręki · **Stan:** w grze, oceniony przez właściciela 2026-12-23. To obrót, nie nowy typ

![Obie ręce na podchwytach z klam. Z prawej ten sam moment z boku](zdjecia/podchwyt-klama.jpg)

![Podchwyty z krawądek nad głową. Prawy jest na granicy, więc świeci się na czerwono](zdjecia/podchwyt-krawadka.jpg)

## Jak wygląda i jak się go łapie

Chwyt otwarty od dołu. Dłoń od spodu, ciągnie się do góry i do siebie, a nogi odpychają się w przeciwną stronę.
Nadgarstek jest na wysokości chwytu. Przy zwykłej klamie wisi pod nią.

## Kiedy trzyma dobrze

Gdy chwyt jest na wysokości brzucha, a stopy stoją pewnie. Im wyżej jest chwyt, tym trudniej, odwrotnie niż przy zwykłej krawądce.

## Liczby

| | Wartość | Skąd |
|---|---|---|
| Kierunek | (0, −1, …) | wynika z obrotu |
| Tarcie i siła | jak [klama](klama.md) i [krawądka](krawadka-20mm.md) | jak zwykły chwyt |
| Trudność | klama 66%, krawądka 100% i brakuje równowagi (model w Pythonie) | klama daje się użyć wszędzie, krawądka tylko w pionie |

## Wyniki prób

| Próba (2026-12-23) | podchwyt z klamy | podchwyt z krawądki |
|---|---|---|
| Plansza w laboratorium | spokojnie: góra, wyścig 0,6 s: góra, wyścig 1 s: góra | spokojnie: góra, wyścig 0,6 s: góra, wyścig 1 s: góra |
| Jedna ręka: pion / przewieszenie 20° | 24% / 52% granicy | 49% / 125% granicy |
| Jedna ręka w pionie: przy brzuchu / nad głową | 23% / 25% | 36% / 66% |
| Obie ręce w pionie | 13% | 26% |
| Postój | spokojny, bez drżenia | spokojny, bez drżenia |
| Dwie ręce na jednym chwycie | mieszczą się, bez drżenia | mieszczą się, bez drżenia |

## Do zapamiętania

- **Krawądka jako podchwyt nadaje się tylko na pion.** W przewieszeniu 20° jedna ręka na niej nie wystarczy i postać odpada.
- **Obie ręce na jednym podchwycie** mieszczą się i spokojnie stoją, ale w szybkim tempie (0,6 s na ruch) łokcie jeszcze przeskakują,
  a nadgarstek wygina się za mocno. Dlatego plansze podchwytów nie mają rzędów z jednym wspólnym chwytem i na trasach też ich tak nie ustawiamy.
- Ciało umie wejść nad podchwyt ([dziennik poprawek](../physics/dziennik-poprawek.md#miejsce-bioder)).
