# Zmęczenie kończyn

Każda ręka i noga ma własną energię od 1 (wypoczęta) do 0 (pusta). Liczy ją `Fatigue`, port `fatigue_model.py`. Wzór i jego źródła są
w [dokumencie 02](../../analiza/02-fizyka-w-naszej-grze.md), sekcja 5.

## Jak to działa

1. **Po każdym kroku** `Balance.Spend` bierze obciążenie kończyny jako ułamek tego, co ten chwyt dałby jej **wypoczętej** w tej samej pozie.
2. **Powyżej 35%** energia ubywa, poniżej wraca, zawsze w równym tempie. Kończyna w powietrzu nic nie niesie, więc odpoczywa.
3. **Zmęczona kończyna ma słabszy chwyt** (`ClimberBody.ContactOf`), najmniej 35% siły. Z tej samej siły korzysta plan bioder, więc ciało samo chroni zmęczoną rękę.

Nikt nie odpada „przez energię". Słabszy chwyt daje mniej siły, a gdy zabraknie jej do równowagi, rośnie `residual`. To dalej jedyna przyczyna upadku.

**Dwa ułamki, łatwo je pomylić:**

| | Względem czego | Do czego |
|---|---|---|
| `Use` | tego, co kończyna ma **teraz**, zmęczona | drżenie |
| obciążenie w `Fatigue.Step` | chwytu **wypoczętego** | zmęczenie |

`Quality` mówi tylko o kącie chwytu i nie zależy od zmęczenia. Inaczej zmęczona ręka wyglądałaby w sygnałach jak źle ustawiona.

**Liczby** są w `ClimberTuning`: `criticalLoad` 0,35, `reserve` 6 s, `recovery` 1,4, `kneeStrength` 0,3. `fatigue = false` wyłącza całość i daje te same przejścia co przed zmęczeniem,
co do bitu.

**Siły wracają tak szybko, jak ubywają** (decyzja właściciela z 2026-12-24). Dłonie na klamach (ok. 17% siły) odzyskują 0,04 energii na sekundę, czyli tyle,
ile zabiera chwyt obciążony w 60%. Kto wspinał się trudno przez 9 s, odpoczywa ok. 8 s. Test: `JugsGiveBackAsFastAsHardHoldsTake`.

## Zgięta noga

Noga ma dwie granice: siłę stopnia i siłę **uda**. Do zmęczenia liczy się ta, której jest bliżej do końca (`Fatigue.KneeUse`).

- **Wysiłek uda** = siła nogi × odległość kolana od linii biodro–kostka, podzielone przez `kneeStrength` (0,3 ciężaru ciała na metr). Prosta noga stoi na kościach i odpoczywa.
- **Skąd 0,3:** największy moment w kolanie jednej nogi to 2,8–3,2 Nm na kilogram ([Šarabon i in. 2021](../../analiza/03-biomechanika.md#źródła)).

| Noga niesie pół ciężaru ciała, kolano | Część siły uda | Po ilu sekundach kończy się zapas |
|---|---|---|
| 170° / 150° / 130° | 6% / 18% / 30% | nigdy |
| 110° | 41% | 107 |
| 90° | 50% | 40 |
| 70° | 58% | 26 |

- **Działa tylko na energię.** Zmęczona noga ma słabszy chwyt i oddaje ciężar rękom, jak każda kończyna. Wykorzystanie i drżenie dalej liczą się od stopnia.
- **W przysiadzie pod niskimi klamami** nogi mają po 10 s 0,76, a po 30 s 0,48. Na prawie prostych (168°) zawsze 1,00.
- Test: `BentLegCostsAsInPython`, `CrouchTiresTheLegs`.

## Co męczy

Pomiar z 2026-12-24 (po zmianie tempa): pion, dwa chwyty na wysokości 1,5 m, dwa stopnie. „Jedna ręka" to 30 s z drugą ręką w powietrzu.

| Chwyty rąk | Stopy | Stanie 20 s, energia rąk | Jedna ręka |
|---|---|---|---|
| klama | stopień | 1,00 | trzyma, energia 1,00 |
| klama | mały stopień | 1,00 | trzyma, 0,83 |
| krawądka | stopień | 1,00 | trzyma, 0,59 |
| oblak łagodny | stopień | 1,00 | trzyma, 0,60 |
| ściskacz wąski | stopień | 1,00 | trzyma, 0,52 |
| mała krawądka | stopień | 1,00 | trzyma, 0,49 |
| dziurka na dwa palce | stopień | 0,99 | trzyma, 0,31 |
| oblak stromy | stopień | 0,79 | brak równowagi po 12,3 s |
| klama | tarcie | 0,73 | brak równowagi po 4,7 s |
| krawądka | tarcie | 0,27 | brak równowagi po 0,7 s |

Dla układu ściany:

- **Odpoczywa się na dobrych stopniach.** Na nich stanie na dwóch rękach męczy tylko na stromych oblakach. Najlepszy odpoczynek dają klamy.
- **Stopnie znaczą więcej niż chwyty.** Bez nich męczy nawet klama.
- **Męczy ręka w powietrzu,** a dokładniej ta druga. Kto długo szuka chwytu, płaci drugą ręką.

## Ściana prób

`TrialWall` to krótka, prowizoryczna ściana do zmęczenia, potknięć, upadku i liny. Zniknie razem z końcem etapu 3.

| Rzędy | Co | Po co |
|---|---|---|
| 1–2 | klamy | łatwy start |
| 3–5 | strome oblaki, małe stopnie | męczą ręce |
| 6 | klamy, dobre stopnie | odpoczynek, 8 s |
| 7–9 | klamy, stopy na gładkiej ścianie | wypoczęty przejdzie, zmęczony nie. Tu zawsze da się odpaść: wystarczy trzymać rękę w powietrzu |
| 10–11 | klamy i przycisk | koniec |

Film z energią na ekranie, najpierw bez odpoczynku, potem z nim: `bash Tools/dev/play.sh RecordRun Trial 170`.
Gracz widzi zmęczenie po ciele, bez pasków: [sygnały](sygnaly.md). Liczby i wykres ostatnich 10 s pokazuje podgląd do strojenia (Select albo Tab), w każdej scenie.

## W testach

- **Próby chwytów, póz i plansz idą bez zmęczenia** (`TestClimb.Rested`, `Ascents.Get`). Mierzą jedną rzecz naraz, a wynik nie może zależeć od tego, jak długo test czeka.
- **Zmęczenie ma własne testy:** `FatigueTests` (wzór i oddawanie ciężaru), `TiredBoardTests` (plansze w pionie obok Pythona) i `TrialWallTests`.
  Przejście ze zmęczeniem daje `Ascents.Tired`.
- **Główna ściana (`SpeedWall`) też idzie bez zmęczenia.** Na gładkim odcinku jest z nim za trudna i czeka na następców z planu [4.7](../../plans/etap-4/4.7-dwie-sciany-testowe.md).
