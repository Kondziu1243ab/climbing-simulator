# Dokumentacja techniczna

Opisuje **jak działa dzisiejszy kod i co już naprawiliśmy**. Zajrzyj tu, zanim zmienisz fizykę, chwyty albo ściany.

| Katalog | Co zawiera |
|---|---|
| [physics/](physics/README.md) | Jak symulacja liczy pozę, siły i sygnały, jak to testować i dziennik poprawek |
| [physics/zmeczenie.md](physics/zmeczenie.md) | Zmęczenie kończyn: co męczy, gdzie się odpoczywa i ściana prób |
| [physics/upadek.md](physics/upadek.md) | Kto puszcza, kiedy spada ciało i skąd gra zna powód |
| [physics/skok.md](physics/skok.md) | Skok: przysiad, wybicie, lot, złapanie, kolor celu i cena |
| [sciany.md](sciany.md) | Ściany głównego trybu: jak dodać nową i co powstaje samo |
| [chwyty/](chwyty/README.md) | Katalog chwytów: karta każdego typu, jego liczby i wyniki prób |

## Co gdzie pisać

| Pytanie | Gdzie |
|---|---|
| **Jak** to działa w kodzie? Co się psuło i czemu? | tutaj |
| **Dlaczego** tak zdecydowaliśmy? Skąd wzór i liczba? | [docs/analiza](../analiza/README.md) |
| **Co** robimy teraz i z jakim testem? | [docs/plans](../plans/README.md) |
| Co budziło **wątpliwości** właściciela? | [docs/concerns](../concerns/README.md) |

Każda informacja ma jedno miejsce, reszta do niej linkuje. Zmieniasz zachowanie? Popraw opis w tym samym commicie, a naprawiony błąd
dopisz do [dziennika](physics/dziennik-poprawek.md).
