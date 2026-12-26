# Fizyka wspinacza: mapa

Cała symulacja to czysty C# w `Assets/Scripts/Core`, bez `MonoBehaviour`. Gra (`Assets/Scripts/Game`) podaje jej wejście i pokazuje wynik.

**Układ:** x w prawo, y w górę po ścianie, z od ściany do gracza. Siły w ciężarach ciała (BW). Krok 0,01 s. Przewieszenie to pochylony wektor
`Up`, a nie obrócona ściana. W symulacji nie ma losowości: to samo wejście daje ten sam wynik co do bitu.

## Jeden krok

Kolejność ustala `ClimberSimulation.Step`:

| | Co się dzieje | Kto | Opis |
|---|---|---|---|
| 0 | Skok: przysiad i cel. Podczas wybicia, lotu i łapania zastępuje kroki 1–5 | `JumpControl`, `Leap` | [skok](skok.md) |
| 1 | Wybór kończyny, celowanie, chwytanie, zwis | `LimbControl` | [kończyny](konczyny-i-chwytanie.md) |
| 2 | Zmienił się zestaw trzymających kończyn? Siły liczymy od nowa | `Balance` | [siły](sily-i-rownowaga.md) |
| 3 | Gdzie mają być biodra: dwie rundy szukania | `HipPlanner` | [poza](poza-i-ruch.md) |
| 4 | Ciało rusza się w tę stronę, z ciężarem i bezwładnością | `BodyMotion.Move` | [poza](poza-i-ruch.md) |
| 5 | Tułów, łokcie, kolana, środek ciężkości | `BodyMotion.BuildPose`, `SkeletonPose` | [poza](poza-i-ruch.md) |
| 6 | Siły na chwytach, brak równowagi i brak zapasu | `Balance` | [siły](sily-i-rownowaga.md) |
| 7 | Ile ten krok kosztował: energia kończyn, świeże chwyty i zapas łaski | `Balance.Spend`, `Fatigue` | [zmęczenie](zmeczenie.md), [pośpiech](sily-i-rownowaga.md#pośpiech) |
| 8 | Zapas łaski się skończył? Puszcza kończyna, potem spada ciało | `FallJudge` | [upadek](upadek.md) |

Podczas upadku liczy się już tylko lot ciała na linie (`BodyMotion.Fall`) i zwisające kończyny. Po 1,3 s `Comeback` stawia postać na ostatnich dobrych chwytach,
a po kolejnych 1,2 s wracają kroki 0–8. W tym czasie `Regrab` pokazuje, jak postać łapie te chwyty jeden po drugim.

Po kroku `ClimberFeedback` zamienia stan w [sygnały dla gracza](sygnaly.md). Obraz, dźwięk i wibracje tylko je czytają i nigdy nie wpływają na symulację.

## Kto co wie

| Plik | Odpowiada za |
|---|---|
| `ClimberBody` | stan wspólny dla wszystkich części: biodra, kończyny, zasięg, chwyt pod celem |
| `ClimberTuning` | wszystkie liczby do strojenia. Scena nie ma własnej kopii |
| `BodyModel`, `SkeletonPose` | wymiary i kości, IK, limity stawów |
| `EffortSolver` | sam rachunek sił, port `effort_solver.py` |
| `GripQuality` | jak dobrze ustawienie ciała pasuje do chwytu |
| `Fatigue` | [zmęczenie](zmeczenie.md): sam wzór, port `fatigue_model.py` |
| `FallJudge` | [upadek](upadek.md): kto puszcza, kiedy spada ciało i dlaczego |
| `Comeback`, `Rope` | [powrót](upadek.md#powrót): dokąd i po jakim czasie postać wraca, jak ciągnie lina |
| `JumpControl`, `Leap` | [skok](skok.md): kolejność i wybór chwytów, fizyka wybicia i przewidywanie, port `jump_model.py` |
| `HoldCatalog`, `BoardLayouts` | chwyty i plansze testowe |
| `Walls`, `Route`, `SpeedWall`, `SprintWall`, `TrialWall` | [ściany głównego trybu](../sciany.md): lista, układanie, ściana 25 m, Sprint i ściana prób |
| `VirtualPlayer`, `PlayerStyle` | [jeden wirtualny gracz](jak-testowac.md#wirtualny-gracz) do testów, pomiarów i nagrań. Używa tego samego wejścia co człowiek |

## Zasady, których pilnuje kod

- **Dłoń gracza reaguje od razu.** Wygładzamy tylko resztę ciała.
- **Każdy ruch ciała płacą chwyty.** Bez tego postać lewituje.
- **Jedna przyczyna odpadnięcia:** brak równowagi ponad tolerancją dłużej niż zapas łaski. Liczy go `GraceUsed`, a skutek należy do `FallJudge`.
- **Trzech miar nie mieszamy:** `use` to drżenie, `residual` brak równowagi teraz, `wobble` brak zapasu.

Uzasadnienia są w [dokumencie 02](../../analiza/02-fizyka-w-naszej-grze.md). Testy i narzędzia: [jak testować](jak-testowac.md).
Co się już psuło: [dziennik poprawek](dziennik-poprawek.md).
