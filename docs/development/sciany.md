# Ściany głównego trybu

Ściana to dane w kodzie. Scena, test, pomiar i najlepszy czas powstają z tej samej listy, więc nic nie może się rozjechać.

## Jak dodać ścianę

1. Nowy plik w `Assets/Scripts/Core/` z układem, na wzór `SpeedWall`. Nazwa z `Route.Finish` jest też nazwą sceny i kluczem najlepszego czasu.
2. Jeden wpis na liście `Walls.All`. Gra startuje na pierwszej ścianie z listy.
3. Menu *Climbing → Rebuild Walls* albo `bash Tools/dev/run.sh Scenes Rebuild 55`. Powstaje scena i trafia na listę scen gry.

Reszta dzieje się sama:

| Co | Skąd wie o nowej ścianie |
|---|---|
| Scena i lista scen gry | `WallBuilder` buduje wszystkie ściany z listy |
| Najlepszy czas | zapisuje się pod nazwą ściany, osobno dla każdej |
| Testy układu i sceny | `RunTests` (miejsce na chwyty i przycisk, brak powtórzonych nazw) i `SceneTests` |
| Wzorzec, ośmiu graczy, nagranie | `Golden`, `Players` i `RecordRun` czytają listę albo nazwę otwartej ściany |

**Czego nie ma automatycznie:** testów przejścia (czas 2–5 min, stawy, praca nóg). Liczą się tylko dla `SpeedWall`, bo przejście całej ściany to
najwolniejsza rzecz w testach. Nowe ściany dostaną je w planie [3.11](../plans/etap-3/3.11-finalny-test-fizyki.md).

## Dzisiejsze ściany

| Ściana | Po co |
|---|---|
| `SpeedWall`, 25 m | główny tryb, zostaje do porównań. Ze zmęczeniem gładki odcinek jest za trudny |
| `TrialWall`, 10 rzędów | prowizoryczna [ściana prób](physics/zmeczenie.md#ściana-prób) do zmęczenia, potknięć i upadku. Zniknie z końcem etapu 3 |

## Układanie rzędów

`Route` układa ścianę rząd po rzędzie i od razu zapisuje ruchy, które ją przechodzą:

- **`Row`:** dwie ręce i dwie stopy. Podajesz chwyt, o ile wyżej, przesunięcie w bok, rozstaw, obrót i rodzaj stopnia.
- **`FarRow`:** daleki sięg. Do rąk sięga się dopiero z wysokich stóp, więc najpierw idą obie.
- **`Finish`:** nazwa, tytuł dla gracza, przycisk i szerokość.
- **`Rest`:** ile sekund wirtualny gracz stoi przed następnym ruchem. Człowiek sam decyduje, gdzie odpocząć.

Stopnie same omijają chwyty z niższych rzędów. Rzędy to dziś jedyny sposób układania. Pojedyncze chwyty i odcinki z wyborem drogi dojdą
w planie [4.7](../plans/etap-4/4.7-dwie-docelowe-sciany.md).
