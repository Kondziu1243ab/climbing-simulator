# Jak testować fizykę

## Kolejność

1. Zmienia się wzór? Najpierw Python (`docs/analiza/modele/`), potem C#.
2. Test z liczbą, który **umie się nie udać**. Popsuj kod na próbę i sprawdź.
3. Testy EditMode, a przed commitem wszystkie [stałe sprawdziany](../../plans/README.md#stałe-sprawdziany).
4. Zmiana widoczna w grze: Play Mode, wirtualny pad, klatki **z ruchu**, a nie z postoju.

```
python docs/analiza/modele/effort_solver.py
python docs/analiza/modele/fatigue_model.py
python docs/analiza/modele/test_boards.py
unity command script recompile
unity command test run --mode editor --filter-type assembly --filter ClimbingSim.Core.Tests
```

## Co mierzyć

| Pytanie | Miara |
|---|---|
| Czy da się przejść? | `AutoClimber` w trzech tempach: 0,3, 0,6 i 1 s ręki w powietrzu |
| Jak blisko upadku? | zużyty zapas łaski, limit 0,8 s |
| Czy ciało ma ciężar? | miara lewitacji, [poza i ruch](poza-i-ruch.md#jak-ciało-tam-idzie) |
| Czy sylwetka jest zdrowa? | największy skok stawu w kroku (dziś 4 cm), przerzuty łokcia, kąt kolana stojącej nogi |
| Czy poradzi sobie człowiek? | gracz z martwą strefą gałki, różną czułością i przerwami: 8 wariantów |
| Ile to kosztuje? | średni czas kroku, limit 1 ms w edytorze (2026-12-23: 0,59 ms) |

**Mierz na głównej ścianie,** nie tylko na sztucznej scenie. Raz uznaliśmy głęboki kucak za rzadki, a zajmował połowę czasu.
**Automat gra równiej niż człowiek.** Sama „góra" nic nie mówi o tym, czy ruch wygląda naturalnie: trzeba obejrzeć nagranie.

## Pułapki narzędzi

- Testy EditMode nie ruszą w Play Mode. Po zmianie trybu czekaj: `unity status --until-ready`.
- Test sceny (`SceneTests`) nie przejdzie, gdy układ zmienił się w kodzie, a sceny nie przebudowano (menu *Climbing → Rebuild …*).
- Po Play Mode sprawdź `git status`. Unity lubi dopisać coś do `ProjectSettings` i do czcionki LiberationSans. Tego nie commitujemy.
- Bieg w Play Mode zapisuje rekord. Po próbie usuń rekord testowy.
- Prawdziwy log edytora to `Logs/Editor.log`.
- Pomiary uruchamiane równolegle z testami zawyżają czas kroku.
