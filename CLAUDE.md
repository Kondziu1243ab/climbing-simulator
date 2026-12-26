# Climbing Simulator

Gra na PC, sterowana padami, w Unity. Dwie osoby spotykają się przy ściankach na siłowni i ścigają się na
**podzielonym ekranie** (jak w It Takes Two): każdy ma swoją kamerę i swoją, identyczną ściankę. Kto pierwszy na górze, wygrywa.
**Główny tryb: pionowa ściana na czas**, jak na zawodach. Zegar zatrzymuje dotknięcie ostatniego elementu, a przejście trwa 2–5 minut.
Trasy techniczne to faza 2 (etap 8).
Wspinaczka wzorowana na **Cairn**: gracz przełącza się między kończynami i steruje każdą ręką i nogą osobno.
Gracze nie mogą sobie przeszkadzać. Postać będzie realistyczna.

Z użytkownikiem rozmawiamy po polsku. Dokumenty po polsku, nazwy w kodzie po angielsku.

**Nie masz pewności, na jakim etapie jesteśmy albo co robić dalej? Zajrzyj do `docs/ROADMAP.md`.** Jest tam aktualny etap,
zadania i decyzje właściciela. Po skończonej pracy zaktualizuj ją w tym samym commicie.

## Skille

- **`climbing-physics`** (`.claude/skills/climbing-physics/`): jak ma działać fizyka. **Załaduj go przed każdą pracą** nad
  kończynami, IK, chwytami, siłami, zmęczeniem, upadkiem, sterowaniem wspinaczką lub budową ścianki. Dotyczy to **każdej zmiany
  w `Assets/Scripts/Core`**, także małej poprawki i samego debugowania. Skill wskaże też właściwy plik w `docs/development`.
- **`unity:using-unity`** (plugin Unity): indeks skilli Unity. Użyj go przed każdym zadaniem w Unity. Przy rozgrywce,
  odczuciach, dźwięku i menu sięgnij w nim po `craft-game-floors`.

Gdy oba pasują, o zachowaniu wspinaczki decyduje `climbing-physics`, a o technikaliach Unity skill Unity.

## Struktura

- `docs/ROADMAP.md`: etapy projektu, stan prac i decyzje właściciela.
- `docs/plans/`: szczegółowy plan każdego podpunktu roadmapy. **Przeczytaj plan, zanim zaczniesz podpunkt.** Sposób pracy opisuje
  `docs/plans/README.md`.
- `docs/development/`: jak działa dzisiejszy kod. `physics/` to fizyka i **dziennik poprawek** (przeczytaj go, zanim zmienisz zachowanie, żeby nie cofnąć
  naprawionego błędu), a `chwyty/` to karta każdego chwytu. Popraw opis w tym samym commicie co kod.
- `docs/concerns/`: wątpliwości właściciela, wyjaśnienia i ich stan. Zajrzyj tu przed zmianą tego, czego dotyczą, i popraw stan po zmianie.
- `docs/climbing-wall-types/`: typy prawdziwych ścianek i szkice ścian do gry. Przeczytaj przed układaniem ściany (4.7, 4.8).
- `docs/analiza/`: research i decyzje projektowe, spis w `docs/analiza/README.md`. Nowe analizy trafiają tutaj.
- `docs/analiza/modele/`: modele fizyki w Pythonie z testami, wzorce do portu na C#. Po każdej zmianie uruchom wszystkie cztery.
- Projekt Unity 6000.7.1f1 (URP) leży w katalogu głównym repo:
  - `Assets/Scripts/Core/`: solver sił, szkielet, symulacja wspinacza, plansze i `VirtualPlayer`, bez `MonoBehaviour`.
    `ClimberSimulation` ustala tylko kolejność kroku. Praca jest w częściach: `LimbControl` (kończyny i chwytanie), `HipPlanner` (plan bioder),
    `BodyMotion` (ciężar i poza), `Balance` (siły i [zmęczenie](docs/development/physics/zmeczenie.md)), `FallJudge` ([upadek](docs/development/physics/upadek.md) i jego powód), `JumpControl` i `Leap` ([skok](docs/development/physics/skok.md)), `Comeback`, `Rope` i `Regrab` ([lina, powrót i łapanie chwytów po upadku](docs/development/physics/upadek.md#lina)). Wspólny stan trzyma `ClimberBody`. Nową rzecz dodaj do właściwej części.
    `ClimberFeedback` liczy sygnały dla gracza (drżenie, ślizganie, kołysanie, zmęczenie, utrata równowagi). Obraz, dźwięk i wibracje tylko je czytają.
    Główny tryb: `Walls` (lista ścian, [jak dodać nową](docs/development/sciany.md)) i `Run` (odliczanie, zegar, meta), jedyny właściciel stanu biegu.
    `HoldCatalog` to jedyna tabela chwytów w kodzie, a `HoldLab` buduje z niej planszę prób dla każdego chwytu.
  - `Assets/Scripts/Game/`: pad, chwyty, widok z kapsuł, `ClimberRagdoll` (ciało w upadku), `ClimberRope` (lina), kamera, główny tryb (`SpeedRun`, `RunHud`), podgląd do strojenia.
  - `Assets/Scenes/`: `SpeedWall` to gra (główny tryb), `Sprint` to pierwsza ściana testowa (4.7), `TrialWall` to prowizoryczna ściana do zmęczenia i upadków, a `TestBoards` i `HoldLab` (jedna plansza na chwyt) służą do strojenia.
  - `Assets/Editor/`: budowanie scen z kodu. `WallBuilder` i `TestBoardsBuilder` (menu *Climbing → Rebuild …*) korzystają ze wspólnych
    `ClimbingScene`, `BoardBuilder`, `HoldPrefabs` i `SceneKit`. Przebudowa usuwa ręczne zmiany w scenie, więc układ zmieniaj w pliku ściany
    albo `BoardLayouts` i przebuduj scenę (pilnuje tego test).
  - `Assets/Tests/EditMode/`: testy w grupach `Solver`, `Body`, `Holds`, `Boards`, `Wall`, `Scene`.
- `Tools/dev/`: testy w trzech fazach, pomiary, wirtualny gracz i nagrania. Opis: `docs/development/physics/jak-testowac.md`.

## Zasady pracy

- Po każdej zmianie w kodzie `bash Tools/dev/test.sh`, po skończonym kawałku grupa tematu, przed commitem `bash Tools/dev/test.sh all`.
- Pliki `.meta` zawsze commitujemy razem z zasobem.
