# Biomechanika wspinaczki: liczby do naszego modelu

Cairn nie ujawnił wzorów, więc liczby bierzemy z badań prawdziwych wspinaczy. Ten dokument mówi, co zmierzono
i gdzie nasz model się z tym zgadza, a gdzie nie. **BW** = ciężar ciała, **MVC** = maksymalna siła chwytu.

🟢 źródło przeczytane · 🟡 znane ze streszczenia lub cytowane w innej pracy

## 1. Ile niosą ręce, a ile nogi

🟡 Statyczna pozycja na czterech chwytach, Noé, Quaine i Martin 2001 (cytowane w 🟢 [Baláš 2014][B14]):

| Ściana | Ręce | Nogi |
|---|---|---|
| Pion | 43% | 57% |
| Przewieszenie 10° | 62% | 38% |

- 🟢 W ruchu na torze wspinaczkowym zmiana jest łagodniejsza: 1° nachylenia to ok. 1% obciążenia stóp [B14].
- 🟢 Mocniej obciążone stopy = mniejsze zużycie tlenu i niższe tętno [B14].
- 🟢 Między ścianą +5°, 0° i −5° obciążenie ręki rośnie o 4–17% BW [E25].
- 🟢 **Prosta ręka i ugięte nogi obciążają dłoń o 23–32% BW bardziej** niż ugięta ręka i proste nogi [E25].
  Popularna rada „wisz na prostych rękach" nie odciąża więc palców. Oszczędza biceps i plecy.
- 🟡 Po oderwaniu stopy siły pionowe przejmują trzy pozostałe chwyty, a poziome głównie dwa po przeciwnej
  stronie. W przewieszeniu rozkład jest bardziej równy (Quaine i Martin).

**Porównanie z naszym modelem** (krawądki 20 mm, dobre stopnie, `effort_solver.py`):

| | 0° | 10° | Przyrost |
|---|---|---|---|
| Pomiar | 43% | 62% | +19 p.p. |
| Model | 20% | 35% | +15 p.p. |

Kierunek i przyrost się zgadzają. **Poziom jest niższy o 20–27 p.p.: nasz wspinacz odciąża ręce lepiej niż prawdziwy.**
Można to wyrównać, zmniejszając `cap` stopni do ok. 1,0, ale wtedy praca nogami daje graczowi mniej. Zostawiamy
model po stronie zabawy i zapisujemy to jako świadome odstępstwo, do sprawdzenia na padzie.

## 2. Siła chwytu, czyli skąd `cap`

- 🟢 Krawądka 20 mm, chwyt półzamknięty, dwie ręce: 148,5% BW, czyli **0,74 BW na rękę** (11 doświadczonych
  wspinaczy) [G19]. To nasz preset `EDGE`.
- 🟡 Krawądka 25 mm, jedna ręka: średnio 629 N, a chwytem otwartym 584 N [V26].
- 🟡 Od ok. 3 cm głębokości krawędź przestaje pomagać. Oblakowi większa głębokość pomaga dalej (Amca 2012).
- 🟢 Badania magnezji są sprzeczne: jedne pokazują wyższe tarcie, inne niższe. Wydłuża ona jednak zwis i pozwala
  zrobić więcej podciągnięć [M18]. Traktujemy ją więc jako premię do siły chwytu, a nie do samego tarcia.
  Tak samo robi Cairn.

## 3. Zmęczenie: siła krytyczna

To najważniejsze odkrycie tej rundy, bo zastępuje zgadywany wzór zmierzonym.

- 🟢 Poniżej **siły krytycznej (CF)** palce wytrzymują bardzo długo. Powyżej zużywa się skończona rezerwa W′ [G19].
- 🟢 CF = **41 ± 6% MVC**, W′ = 30 882 N·s, czyli ok. 31 sekund pełnej siły (cykl 7 s pracy, 3 s przerwy) [G19].
  Drugie badanie, inną metodą: **38,8 ± 8,8%** [C24].
- 🟢 Gdy wspinacz ciśnie z całej siły przez 4 minuty, siła spada i zatrzymuje się na CF, a nie na zerze [C24].
  **Zmęczona ręka jest słabsza, ale nie bezsilna.** To naturalne „zawsze da się wrócić".
- 🟡 Rezerwa wraca wykładniczo, tym szybciej, im niższe obciążenie (model W′bal, Skiba 2015, kolarstwo).
  Dla palców czasu powrotu nie zmierzono. W grze i tak musi być dużo krótszy.

Model i testy: [`modele/fatigue_model.py`](modele/fatigue_model.py). Z parametrami badanych daje:

| Obciążenie | Model | Pomiar |
|---|---|---|
| 80% MVC | 79 s | 75 ± 29 s |
| 60% MVC | 162 s | 235 ± 150 s |
| 45% MVC | 768 s | 626 ± 360 s |

To sprawdzian spójności, a nie niezależny dowód, bo CF i W′ wyznaczono z tych samych prób.
W grze czas jest skrócony ok. czterokrotnie.

**Udo.** Największy moment prostowania kolana u zdrowych mężczyzn, w Nm na kilogram masy ciała: 2,92–3,45 przy średnio zgiętym kolanie i 2,50–3,06 przy mocno zgiętym
(95% przedziały ufności, metaanaliza 411 badań [S21]). Bierzemy ok. 3 Nm/kg na nogę, czyli 0,3 ciężaru ciała na metr. Praca nie mówi wprost, że to jedna noga, ale odrzuca pomiary obu naraz.
Tempo męczenia uda to nasze założenie: takie samo jak dla palców.

## 4. Technika, którą model powinien nagradzać

🟢 Przegląd zasad ruchu we wspinaczce [M26]:

- **Ruch ma trzy fazy:** przesunięcie ciężaru → przełożenie kończyny → stabilizacja. Nasza symulacja robi to samo.
- **Trzy punkty podparcia** to podstawa, zwykle z przewagą ręki i przeciwnej nogi.
- „Drzwi od stodoły" pojawiają się, gdy środek ciężkości jest poza linią dwóch punktów podparcia.
- Środek ciężkości blisko ściany skraca ramię siły i poprawia kierunek nacisku na chwyty.
- Dynamiczne ruchy: lepiej lekko przestrzelić i złapać tuż przed martwym punktem. W udanych skokach nogi dają
  1,8 raza więcej siły niż ręce.

🟡 Uwaga na mit: w badaniu z 2024 r. samo trzymanie bioder dalej od ściany nie podniosło kosztu energii całego
ciała, za to tempo tak (Young i in., J Exp Biol). Biodra przy ścianie odciążają **palce**, nie serce.

## 5. Czego nie znaleźliśmy

Czasu powrotu W′ dla palców · siły na typowych chwytach z siłowni (klama, oblak, ściskacz) · oryginału Noé 2001
(płatny). Presety klamy, oblaka, chwytu bocznego i stopni są więc **naszym szacunkiem**.

## Źródła

[B14]: https://pmc.ncbi.nlm.nih.gov/articles/PMC4327382/
[E25]: https://pmc.ncbi.nlm.nih.gov/articles/PMC13236747/
[G19]: https://eprints.glos.ac.uk/6380/1/6380%20Fryer%20(2019)%20The%20determination%20of%20finger%20flexor%20critical%20force%20in%20rock%20climbers.pdf
[C24]: https://pmc.ncbi.nlm.nih.gov/articles/PMC11365833/
[M18]: https://pmc.ncbi.nlm.nih.gov/articles/PMC5841679/
[V26]: https://pmc.ncbi.nlm.nih.gov/articles/PMC13509331/
[M26]: https://www.mdpi.com/2411-5142/11/1/103
[S21]: https://www.frontiersin.org/journals/physiology/articles/10.3389/fphys.2021.767941/full

- [B14] Baláš i in. 2014, obciążenie stóp a nachylenie ściany
- [E25] Eur J Appl Physiol 2025, siły i mięśnie przy trzech nachyleniach, 14 osób
- [G19] Giles i in. 2019, siła krytyczna zginaczy palców
- [C24] 2024, walidacja 4-minutowego testu siły krytycznej
- [M18] 2018, magnezja a podciąganie (z przeglądem badań tarcia)
- [V26] kinematyka palców w czterech chwytach
- [M26] Biomechanical Principles and Techniques: A Systematization for Sport Climbing
- [S21] Šarabon, Kozinc i Perman 2021, normy siły prostowania i zginania kolana
- Ze streszczeń: Noé, Quaine i Martin 2001 (Gait & Posture 13, 86–94), Quaine i Martin 1999, Amca i in. 2012,
  Skiba i in. 2015, [Young i in. 2024](https://doi.org/10.1242/jeb.246943)
