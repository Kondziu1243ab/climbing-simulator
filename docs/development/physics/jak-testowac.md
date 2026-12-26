# Jak testować fizykę

## Kolejność

1. Zmienia się wzór? Najpierw Python (`docs/analiza/modele/`), potem C#.
2. Test z liczbą, który **umie się nie udać**. Popsuj kod na próbę i sprawdź.
3. Testy w trzech fazach, jak niżej.
4. Zmiana widoczna w grze: Play Mode, wirtualny gracz, klatki **z ruchu**, a nie z postoju.

| Faza | Kiedy | Komenda | Czas (2026-12-23) |
|---|---|---|---|
| 1 | po każdej zmianie | `bash Tools/dev/test.sh` (grupy `Solver` i `Body`) | 24 s |
| 2 | po skończonym kawałku | `bash Tools/dev/test.sh Holds` (grupa tematu, może być kilka) | 25–70 s |
| 3 | przed commitem | `bash Tools/dev/test.sh all` (wszystko i cztery modele w Pythonie) | 5 min (2026-12-24) |

Czas liczy też kompilację. Skrypty działają w Git Bash, z otwartym edytorem poza Play Mode.

## Gdzie jest który test

Każda klasa testów ma dokładnie jedną grupę, pilnuje tego `GroupTests`. Grupa to zarazem folder w `Assets/Tests/EditMode/`.

| Grupa | Co sprawdza |
|---|---|
| `Solver` | rozkład sił w jednej, nieruchomej pozie i zgodność z Pythonem |
| `Body` | kończyny, pozę, ciężar, zmęczenie, pośpiech, sygnały, upadek i skok |
| `Holds` | tabelę chwytów, karty i [laboratorium](../chwyty/README.md#laboratorium): te same próby dla każdego typu |
| `Boards` | przejścia plansz P1–P13 i samego wirtualnego gracza |
| `Wall` | układ każdej ściany, przejście głównej, bieg na czas i to, czy skakanie nie wygrywa każdej gry |
| `Scene` | zgodność scen z kodem |

- **Pomocniki są w `Support/TestClimb`** (ustawienie postaci, ruch, sprawdzenie pozy). Nie kopiuj ich do klasy testów.
- **Nie uruchamiaj w teście własnego przejścia planszy.** `Ascents.Get(plansza, tempo)` przechodzi każdą raz i pamięta wynik: skoki stawów,
  przerzuty łokci, łokieć po złej stronie, zapas łaski, obciążenie rąk. Potrzebujesz nowej miary? Dodaj ją do `Ascent`.
- **Testy idą bez zmęczenia i bez odpadania, chyba że mówią inaczej.** `TestClimb.Create` i `Ascents.Get` je wyłączają (`fatigue`, `canFall`), bo mierzą jedną rzecz naraz:
  test pozy nie może zależeć od tego, czy ktoś właśnie spadł. Jedno i drugie włącza `new ClimberTuning()` albo `Ascents.Tired`. Więcej: [zmęczenie](zmeczenie.md#w-testach).

- **Wirtualny gracz domyślnie kończy na pierwszym upadku** (`PlayerStyle.Falls` 0). Z `Falls` większym od zera wspina się po nim dalej, a najpierw odpoczywa do połowy sił (`EnergyAfterFall`).
- **Skrypt pomiarowy musi mieć własny limit czasu.** Pętla, która przekroczy limit komendy, dalej liczy się w edytorze i blokuje wszystko następne.

## Narzędzia

W `Tools/dev/`, poza `Assets`, więc nie trafiają do gry.

| Komenda | Co robi |
|---|---|
| `recompile.sh` | kompiluje i pokazuje błędy |
| `run.sh Golden Save`, potem `Compare` | skrót każdego kroku na wszystkich planszach. Przed refaktorem i po nim ma być identyczny co do bitu |
| `run.sh Golden CompareRested` | to samo co `Compare`, ale bez zmęczenia. Wzorzec musi być też zapisany bez niego |
| `run.sh Golden CompareWithoutFalls` | to samo co `Compare`, ale kto straci równowagę, wspina się dalej. Pokazuje, czy zmieniło się coś poza upadkiem |
| `run.sh Golden CompareWithoutRope` | to samo co `Compare`, ale upadek kończy się na ziemi, jak przed liną |
| `run.sh Players`, `Players Mistakes` | ośmiu różnych ludzi z padem na ścianach głównego trybu, bez błędów i z błędami, bez grafiki |
| `run.sh Legs`, `Legs Costs` | praca nóg na głównej ścianie: kąt kolan, kucak, każdy koszt bioder osobno |
| `run.sh Robustness` | najtrudniejsze plansze z lekko zmienionymi parametrami |
| `run.sh StepCost` | czas jednego kroku. Nie uruchamiaj niczego obok |
| `run.sh Scenes Rebuild` | buduje sceny z kodu |
| `play.sh RecordRun` | cały bieg w Play Mode z wirtualnym padem, nagranie w `Recordings/`, sprzątanie po sobie |
| `play.sh RecordRun Mistakes` | to samo z graczem, który się myli |
| `play.sh RecordRun Trial 170` | ściana prób z energią na ekranie: najpierw bez odpoczynku, potem z nim |
| `play.sh RecordRun Puzzles` | krótkie sceny bez wyjaśnień: czy człowiek rozumie sygnały. Odpowiedzi są w planie [3.2](../../plans/etap-3/3.2-drzenie.md) |
| `play.sh RecordRun Falls` | dziesięć upadków. Powód z gry pojawia się 1,5 s po upadku, żeby najpierw dało się pomyśleć samemu. Odpowiedzi w planie [3.5](../../plans/etap-3/3.5-odpadniecie.md) |
| `play.sh RecordRun Bodies 100` | wygląd upadku: pięć puszczeń, każde z przodu i z boku 4 razy wolniej |
| `play.sh RecordRun Ropes 100` | lina i powrót: połowa ściany, trzy upadki pod rząd na P6 i za krótki skok. Pisze czas bez sterowania, siłę liny i czy ciało nie weszło w ścianę |
| `play.sh RecordRun Rescue 105` | bieg głównego trybu na ścianie prób z graczem, który odpada i wspina się dalej: zegar, napisy, meta |
| `play.sh RecordRun TiredHand 105` | to samo z graczem, któremu puszcza zmęczona ręka (pytanie [C15](../../concerns/2026-12-24-zagadki-zmeczenia.md#c15-scena-1-nic-nie-widać)) |
| `run.sh Balance FallsTrial 57` | szesnastu graczy z liną na ścianie prób: czas, upadki i ich powody, energia, ruch kolan i łokci. Są też `FallsSprint`, `FallsMain`, skoki (`JumpsTrial`…) i tempo (`HasteTrial`, `HasteSprint`) |
| `play.sh RecordRun Jumps 210` | sześć skoków z opisem i cała ściana prób bez skrótów i ze skrótami |
| `play.sh RecordRun Sprint 230` | ściana Sprint łukiem, potem samo rozwidlenie skokami |
| `run.sh Scenes Picture` | obraz całej otwartej ściany z przodu |
| `play.sh RecordRun Technique 330` | ta sama ściana trzy razy: dobra technika, pająk i pająk, który się poprawia |
| `play.sh RecordRun Shortcuts` | bieg na otwartej ścianie z graczem, który skacze z głową |
| `play.sh RecordRun Lab` | plansze jednej grupy chwytów w Play Mode: film, arkusz klatek i zdjęcie do każdej karty. Grupę ustawia `Group` w skrypcie |
| `python Tools/dev/hold_cards.py 2026-12-23` | wpisuje do kart wyniki prób z ostatniego `test.sh Holds`, z podaną datą |
| `python Tools/dev/hold_difficulty.py` | trudność każdego chwytu w modelu, także tych z propozycji |
| `python Tools/dev/check_docs.py` | sprawdza linki w dokumentacji i plany |

## Co mierzyć

| Pytanie | Miara |
|---|---|
| Czy da się przejść? | równy gracz w trzech tempach: 0,3, 0,6 i 1 s ręki w powietrzu |
| Jak blisko upadku? | zużyty zapas łaski, limit 0,8 s |
| Czy ciało ma ciężar? | miara lewitacji, [poza i ruch](poza-i-ruch.md#jak-ciało-tam-idzie) |
| Czy sylwetka jest zdrowa? | największy skok stawu w kroku (dziś do 5 cm), przerzuty łokcia, sekundy z łokciem przed klatką lub nad głową (`ElbowAcross`), kąt kolana stojącej nogi |
| Czy poradzi sobie człowiek? | ośmiu graczy z martwą strefą gałki, różną czułością i przerwami, potem ci sami z błędami |
| Ile to kosztuje? | średni czas kroku, limit 1 ms w edytorze (2026-12-23: 0,66 ms) |

**Mierz na głównej ścianie,** nie tylko na sztucznej scenie. Raz uznaliśmy głęboki kucak za rzadki, a zajmował połowę czasu.
**Równy gracz gra lepiej niż człowiek.** Sama „góra" nic nie mówi o tym, czy ruch wygląda naturalnie: trzeba obejrzeć nagranie.

## Wirtualny gracz

Jest jeden: `VirtualPlayer`. Trzyma przycisk, prowadzi gałkę do chwytu, puszcza i czeka, tym samym wejściem co człowiek. Trasę zna na pamięć
z listy ruchów ściany. Kim jest, mówi `PlayerStyle`, i tylko tam ustawia się rękę, tempo, kolejność i błędy:

| Styl | Do czego |
|---|---|
| domyślny | równa ręka bez błędów. Mierzy plansze i chwyty |
| `People` | ośmiu ludzi z padem, bez błędów |
| `PeopleWithMistakes` | ci sami z błędami, każdy z własną kolejnością ruchów |

Do każdego można dodać skoki na skróty (`Jumps`): `Never` (domyślnie), `Wisely` albo `Always`. Przed każdym rzędem gracz szuka wyższego, do którego da się skoczyć, i omija rzędy
pomiędzy. Przed skokiem patrzy tylko na kolor chwytów, jak człowiek: bez zielonego wspina się dalej. Skok, którego wymaga sama ściana (`ClimbMove.Jump`), robi każdy.
Co znaczy „z głową”: [skok](skok.md#cena).

| Błąd | Co się dzieje | Szansa na ruch |
|---|---|---|
| zły chwyt | kończyna idzie na najbliższy wolny chwyt obok właściwego | 3% |
| za wczesne puszczenie | przycisk puszczony, gdy zostało 35–80% drogi. Kończyna zwykle wraca na stary chwyt | 5% |
| zawahanie | kończyna wisi w powietrzu 0,5–1,5 s dłużej | 10% |

**Te szanse to szacunek.** Nikt jeszcze nie zmierzył prawdziwych graczy.

- **Ten sam numer daje to samo przejście.** Błędy są losowane z numeru gracza (`Seed`) przed startem, więc tempo nie zmienia tego, gdzie się pomyli.
- **Kolejność** (`Order`) zmienia się wewnątrz rzędu: według planu, najpierw stopy, najpierw ręce albo mieszana.
- **Uczy się na upadku** (3.8). Po pierwszym odpoczywa do połowy sił, po każdym następnym prawie do pełna (`EnergyAfterFalls`), także w miejscach na oddech wyżej. Przestaje czekać, gdy widzi, że siły nie wracają,
  a feralny fragment powtarza w kolejności z planu ściany, nie w swojej. Bez upadków gra dokładnie tak samo jak przedtem.
- **Kto nie dosięga, robi najpierw resztę rzędu** i wraca. Po czterech próbach się poddaje.
- **Dwa chwyty 5 cm od siebie** (P1, czwarty rząd) mylą gracza z martwą strefą: gałka staje między nimi. Na ścianach minimum to 12 cm.

## Pułapki narzędzi

- Testy EditMode nie ruszą w Play Mode. Po zmianie trybu czekaj: `unity status --until-ready`.
- Test sceny (`SceneTests`) nie przejdzie, gdy układ zmienił się w kodzie, a sceny nie przebudowano (menu *Climbing → Rebuild …*).
- `play.sh` sprząta po Play Mode, ale sprawdź `git status`. Unity lubi dopisać coś do `ProjectSettings` i do czcionki LiberationSans. Tego nie commitujemy.
- Bieg w Play Mode zapisuje rekord. `play.sh` usuwa go po próbie.
- Prawdziwy log edytora to `Logs/Editor.log`.
- Pomiary uruchamiane równolegle z testami zawyżają czas kroku.
- W Pythonie na Windows `bash` to nie Git Bash. Podaj pełną ścieżkę, bo skrypt cicho nie zrobi nic.
- **Jedno przejście to za mało na wniosek.** P4 raz spada, a raz nie, po zmianie o 1 cm. Porównuj warianty na kilkunastu przejściach naraz
  (`run.sh Robustness`), a celowe usterki powtórz na końcowej wersji kodu.
- **Test nie bierze limitu z kodu, który sprawdza.** Limit nadgarstka czytany z `BodyModel` przyjąłby każdą liczbę.
- **Pętla w teście musi mieć limit kroków.** Test bez końca zawiesza cały edytor, a pomaga tylko zamknięcie go (zdarzyło się przy celowej usterce w skoku).
- Pythona uruchamiaj z pliku. `python -` zawiesza się w tym środowisku.
