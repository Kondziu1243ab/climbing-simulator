# Zmęczenie kończyn

Każda ręka i noga ma własną energię od 1 (wypoczęta) do 0 (pusta). Liczy ją `Fatigue`, port `fatigue_model.py`. Wzór i jego źródła są
w [dokumencie 02](../../analiza/02-fizyka-w-naszej-grze.md), sekcja 5.

## Jak to działa

1. **Po każdym kroku** `Balance.Tire` bierze obciążenie kończyny jako ułamek tego, co ten chwyt dałby jej **wypoczętej** w tej samej pozie.
2. **Powyżej 35%** energia ubywa, poniżej wraca, coraz wolniej. Kończyna w powietrzu nic nie niesie, więc odpoczywa.
3. **Zmęczona kończyna ma słabszy chwyt** (`ClimberBody.ContactOf`), najmniej 35% siły. Z tej samej siły korzysta plan bioder, więc ciało samo chroni zmęczoną rękę.

Nikt nie odpada „przez energię". Słabszy chwyt daje mniej siły, a gdy zabraknie jej do równowagi, rośnie `residual`. To dalej jedyna przyczyna upadku.

**Dwa ułamki, łatwo je pomylić:**

| | Względem czego | Do czego |
|---|---|---|
| `Use` | tego, co kończyna ma **teraz**, zmęczona | drżenie |
| obciążenie w `Fatigue.Step` | chwytu **wypoczętego** | zmęczenie |

`Quality` mówi tylko o kącie chwytu i nie zależy od zmęczenia. Inaczej zmęczona ręka wyglądałaby w sygnałach jak źle ustawiona.

**Liczby** są w `ClimberTuning`: `criticalLoad` 0,35, `reserve` 8 s, `recovery` 3. `fatigue = false` wyłącza całość i daje te same przejścia co przed zmęczeniem,
co do bitu.

## Co męczy

Pomiar z 2026-12-24: pion, dwa chwyty na wysokości 1,5 m, dwa stopnie. „Jedna ręka" to 30 s z drugą ręką w powietrzu.

| Chwyty rąk | Stopy | Stanie 20 s, energia rąk | Jedna ręka |
|---|---|---|---|
| klama | stopień | 1,00 | trzyma, energia 1,00 |
| klama | mały stopień | 1,00 | trzyma, 0,87 |
| krawądka | stopień | 1,00 | trzyma, 0,69 |
| oblak łagodny | stopień | 1,00 | trzyma, 0,68 |
| ściskacz wąski | stopień | 1,00 | trzyma, 0,58 |
| mała krawądka | stopień | 1,00 | trzyma, 0,57 |
| dziurka na dwa palce | stopień | 1,00 | trzyma, 0,47 |
| oblak stromy | stopień | 0,83 | brak równowagi po 16,5 s |
| klama | tarcie | 0,81 | brak równowagi po 5,5 s |
| krawądka | tarcie | 0,44 | brak równowagi po 0,4 s |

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
| 6 | klamy, dobre stopnie | odpoczynek |
| 7–8 | klamy, stopy na gładkiej ścianie | wypoczęty przejdzie, zmęczony nie. Tu zawsze da się odpaść: wystarczy trzymać rękę w powietrzu |
| 9–10 | klamy i przycisk | koniec |

Film z energią na ekranie, najpierw bez odpoczynku, potem z nim: `bash Tools/dev/play.sh RecordRun Trial 170`.
Na planszach testowych i w laboratorium energię pokazuje podgląd do strojenia (Select albo Tab). Na ścianach z zegarem podglądu nie ma. Gracz ma ją widzieć po ciele, bez pasków: plan [3.2](../../plans/etap-3/3.2-drzenie.md).

## W testach

- **Próby chwytów, póz i plansz idą bez zmęczenia** (`TestClimb.Rested`, `Ascents.Get`). Mierzą jedną rzecz naraz, a wynik nie może zależeć od tego, jak długo test czeka.
- **Zmęczenie ma własne testy:** `FatigueTests` (wzór i oddawanie ciężaru), `TiredBoardTests` (plansze w pionie obok Pythona) i `TrialWallTests`.
  Przejście ze zmęczeniem daje `Ascents.Tired`.
- **Główna ściana (`SpeedWall`) też idzie bez zmęczenia.** Na gładkim odcinku jest z nim za trudna i czeka na następców z planu [4.7](../../plans/etap-4/4.7-dwie-docelowe-sciany.md).
