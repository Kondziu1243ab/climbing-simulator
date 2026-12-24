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
| `Sprint`, 25 m | pierwsza [ściana testowa](../plans/etap-4/4.7-dwie-sciany-testowe.md): szybka wspinaczka na dobrych chwytach |
| `TrialWall`, 10 rzędów | prowizoryczna [ściana prób](physics/zmeczenie.md#ściana-prób) do zmęczenia, potknięć i upadku. Zniknie z końcem etapu 3 |

## Sprint

`SprintWall`: prawie prosty start, przerwa 0,9 m tylko na skok, wąż, rozwidlenie i finisz. Na rozwidleniu łuk w lewo kosztuje czas, a dwa skoki prosto w górę kosztują siły.
Pomiary i lista rzeczy do poprawy: [wynik w planie 4.7](../plans/etap-4/4.7-dwie-sciany-testowe.md#wynik-ściany-sprint-2026-12-25). Pilnuje tego `SprintWallTests`.

## Układanie ściany

`Route` układa ścianę od dołu i od razu zapisuje ruchy, które ją przechodzą:

- **`Row`:** dwie ręce i dwie stopy. Podajesz chwyt, o ile wyżej, przesunięcie w bok, rozstaw, obrót i rodzaj stopnia.
- **`FarRow`:** daleki sięg. Do rąk sięga się dopiero z wysokich stóp, więc najpierw idą obie.
- **`One`:** jeden chwyt dla następnej ręki. Ręce idą na zmianę, a stopnie układają się same co 35 cm. Podajesz, gdzie ma być środek ciała, a chwyt ląduje po stronie swojej ręki.
- **`Gap`:** przerwa tylko na skok. Pod nią postaw rząd dobrych chwytów.
- **`Fork`:** dwie drogi, łatwa i śmiała. Zaczynają się w tym samym rzędzie i kończą na tej samej wysokości, tą samą ręką. Za nimi postaw rząd, w którym się spotkają.
- **`Finish`:** nazwa, tytuł dla gracza, przycisk i szerokość.
- **`Rest`:** ile sekund wirtualny gracz stoi przed następnym ruchem. Człowiek sam decyduje, gdzie odpocząć.

Stopnie same omijają niższe chwyty. Śmiałą drogę ma `BoardLayout.Bold`: ta sama ściana z innymi ruchami, `null`, gdy droga jest jedna.

**Pułapki przy pojedynczych chwytach:**

- **Stopa najwyżej 1,3 m pod następnym chwytem** (`FeetBelow`). Przy 1,4 m ręka nie sięga i nikt nie przechodzi.
- **Rząd po pojedynczych chwytach** zaczyna się od obu stóp, bo niższa dłoń ma daleko. Jego stopnie leżą 10 cm niżej, inaczej kolano mocniej przeskakuje obok biodra. Całkiem naprawi to dopiero [3.8](../plans/etap-3/3.8-plansze-trudne.md).
- **Drogi rozwidlenia mogą na siebie zachodzić.** Test `WallHasRoomForTheClimberAndItsButton` pokaże, które chwyty. Najprościej odsunąć jedną drogę w bok.
