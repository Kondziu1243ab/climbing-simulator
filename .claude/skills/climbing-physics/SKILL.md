---
name: climbing-physics
description: Jak ma działać fizyka wspinaczki w tej grze (wzór - Cairn). Użyj ZAWSZE przed projektowaniem, pisaniem, strojeniem lub debugowaniem czegokolwiek, co dotyczy ruchu kończyn, IK, pozy ciała, chwytów, chwytania, sił, stabilności, środka ciężkości, zmęczenia, staminy, drżenia, odpadnięcia, ragdolla, sterowania wspinaczką na padzie albo budowy ścianki i tras. Use for any climbing, limb, hold, grip, stamina, balance, fall or wall-design work in this game.
---

# Fizyka wspinaczki

Zasady wiążące dla kodu wspinaczki. Uzasadnienia i źródła:

- Wzory, presety, strojenie, kolejność prac: `docs/analiza/02-fizyka-w-naszej-grze.md`. **Przeczytaj przed pisaniem kodu wspinaczki.**
- Co wiadomo o Cairn, a czego nie: `docs/analiza/01-cairn-fizyka-wspinaczki.md`. Przeczytaj, gdy pada pytanie „jak to robi Cairn".
- Działający solver z testami: `docs/analiza/modele/effort_solver.py` (`python3`, wymaga numpy). Wzorzec do portu na C#.

## Model w skrócie

Dwa współpracujące moduły, jak w Cairn:

1. **Poza (IK).** Gracz przesuwa jedną kończynę, a biodra, tułów i reszta dostosowują się proceduralnie. Bez gotowych animacji na ścianie.
2. **Wysiłek i stabilność.** Z kontaktów i środka ciężkości liczymy siłę na każdej kończynie. Z niej wynika zmęczenie, drżenie i odpadnięcie.

Kolejność w `FixedUpdate`: wejście → wybór chwytu → poza → siły → zmęczenie → stan. Grafika, dźwięk i wibracje tylko czytają stan.

## Zasady

1. **Na ścianie IK + solver, ragdoll dopiero przy upadku.** Nie buduj wspinaczki na sprężynach jointów.
2. **Solver i zmęczenie to czysty C#** bez `MonoBehaviour`, z testami EditMode odtwarzającymi przypadki z `effort_solver.py`.
3. **Chwyt to dane:** kierunek `g`, tarcie `μ`, maksymalna siła `cap`. Trudność wynika z tych liczb i z obrotu chwytu, a nie z wyjątków w kodzie.
4. **Nie mieszaj miar.** `load/cap` = drżenie i zużycie energii. `residual` = brak równowagi teraz. `wobble` = brak zapasu.
5. **Nie dopisuj reguł, które solver już daje** (premia za nogi, kara za przewieszenie, bonus za przekątną). Ta ostatnia jest w pionie wręcz fałszywa.
6. **Dwa punkty podparcia wymagają tolerancji `residual`**, inaczej każdy szybki ruch kończy się karą.
7. **Wybrana dłoń reaguje natychmiast.** Wygładzamy tylko resztę ciała.
8. **Kończynę wybiera się po części ciała** (stały przycisk), nigdy po położeniu na ekranie.
9. **Celowanie z magnesem.** Bierz najlepszy chwyt w promieniu, nie wymagaj trafienia co do piksela.
10. **Ostrzeżenie przed karą.** Drżenie, oddech i wibracje przychodzą przed puszczeniem, a z każdej słabej pozycji da się wrócić.
11. **Równe szanse.** Ten sam prefab ścianki, te same parametry i krok fizyki dla obu graczy. Zero losowości w wyniku.
12. **Frajda przed realizmem.** Twórcy Cairn poluzowali gibkość, bo realistyczna mniej bawiła.

## Praca ze skillami Unity

Szczegóły Unity bierz przez skill `unity:using-unity`: `craft-game-floors` (kamera, ruch postaci, odczucia),
`fix-3d-physics-collisions` (kolizje, raycasty), `unity-cli` i `unity-pipeline` (kompilacja, testy, Play Mode).

## Uczciwość

Wzory, presety i progi są **nasze**. Cairn ich nie ujawnił, więc nie przypisuj ich tej grze. Zmęczenie to hipoteza
do strojenia. Gdy testy na padzie pokażą coś innego, popraw dokument 02 i ten skill w tym samym commicie.
