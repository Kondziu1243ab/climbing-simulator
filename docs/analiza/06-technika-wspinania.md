# Technika wspinania: co jest poprawne, jakie są błędy i ile mają kosztować

Research z 2026-12-25 do planu [3.13](../plans/etap-3/3.13-koszt-techniki.md). Powód: na filmie ze Sprintu postać weszła jak pająk i nic jej to nie kosztowało
([C20–C22](../concerns/2026-12-25-pajak-na-sprincie.md)).

**Decyzja właściciela (2026-12-25): zła technika jest dozwolona, a nawet pożądana, bo daje graczowi wybór. Musi jednak kosztować, przede wszystkim siły nóg.**

🟢 źródło przeczytane · 🟡 znane ze streszczenia albo z opisu w wyszukiwarce · ⚪ nasz szacunek lub decyzja

## 1. Jak wygląda poprawna technika

| Zasada | Dlaczego działa |
|---|---|
| **Pchaj nogami, ręce tylko trzymają równowagę** | 🟢 Nogi są większe i silniejsze, a mięśnie nóg i bioder pracują dłużej niż mięśnie rąk [W][M26]. 🟢 Mocniej obciążone stopy to niższe tętno i zużycie tlenu [B14] |
| **Najpierw stopy, potem ręka.** Wstań na prostą nogę i dopiero sięgaj | 🟢 Zasięg kończy się tam, gdzie kończy się wyprostowane ciało. Kto sięga z ugiętych nóg, trzyma się zgiętymi rękami [W] |
| **Ręce proste, gdy tylko się da** | 🟢 Zwis na prostych rękach męczy palce tak samo, ale odciąża łokieć i bark [E23] |
| **Biodra blisko ściany** | 🟢 Krótsze ramię siły, lepszy kierunek nacisku na stopnie [M26][W] |
| **Trzy punkty podparcia** i ruch w trzech fazach: przesuń ciężar, przełóż kończynę, uspokój ciało | 🟢 [M26] |
| **Równe tempo i odpoczynek na dobrych chwytach** | 🟢 Pośpiech to niedokładne stopy i zbędne upadki [H][SE]. 🟢 We wspinaczce lodowej lepsza połowa zawodników zrobiła mniej ruchów (24 zamiast 33) i krócej odpoczywała, ale tyle samo razy [T24] |

**Ważny wyjątek.** 🟢 Prosta ręka przy **ugiętych nogach** obciąża dłoń o 23–32% ciężaru ciała mocniej niż ugięta ręka przy prostych nogach [E25]. Kucanie szkodzi więc podwójnie:
pali uda i dokłada ciężaru palcom.

## 2. Najczęstsze błędy

Pięć przeczytanych poradników: The Climbing Hangar [H], Send Edition [SE], Bouldering Boss [BB], Human Kinetics [HK] i Wikibooks [W]. To rady trenerów, nie pomiary.

| Błąd | Kto wymienia | Co kosztuje według nich |
|---|---|---|
| Ciągnięcie rękami zamiast pchania nogami | wszystkie pięć | małe mięśnie rąk szybko się kończą |
| Niedokładne, niecelowe stawianie stóp | H, SE, BB, W | gorsza równowaga, poprawki, więcej pracy rąk |
| Za mocne ściskanie chwytów | H, SE, BB, W | palą się przedramiona |
| Pośpiech albo wahanie w połowie ruchu | H, SE, W | niedokładność, upadki, zmarnowane siły |
| Biodra daleko od ściany, „jak po drabinie" | SE, BB, W | ręce trzymają to, co powinny nogi |
| Zgięte ręce | BB, W | biceps pracuje bez przerwy |
| Skok tam, gdzie da się wejść spokojnie | BB | dużo sił, ryzyko dla barków |

**Kucania („pająka") żaden z poradników nie wymienia wprost.** Wikibooks opisuje jego skutek: sięganie z ugiętego kolana zamiast wstania. Koszt kucania wyprowadzamy więc z siły mięśni,
a nie z porad.

## 3. Ile kosztuje zgięta kończyna

**Zgięta kończyna działa jak dźwignia.** Im dalej kolano od linii biodro–kostka (albo łokieć od linii bark–nadgarstek), tym większy moment musi utrzymać mięsień. Prosta stoi albo wisi na kościach.

| Co | Pomiar | Skąd |
|---|---|---|
| Największy moment jednego kolana | 🟢 ok. 3 Nm/kg, przy mocno zgiętym 2,5–3,1 | [S21] |
| Uda powyżej progu, który wytrzymują długo | 🟡 męczą się 4–5 razy szybciej niż tuż pod nim | [BU12] |
| Zgięcie stawu | 🟢 Kolano zgięte mocniej niż w najsilniejszym ustawieniu (ok. 76° od prostej nogi) wytrzymuje krócej i zużywa więcej tlenu | [K26] |
| Biceps na rękach zgiętych do 90° i 135° | 🟢 pracuje ok. 5 razy mocniej niż na prostych. Najszerszy grzbietu 3 razy i 2 razy mocniej | [E23] |
| Palce przy tych samych kątach | 🟢 bez różnicy | [E23] |
| Największy moment jednego łokcia bez treningu | 🟡 ok. 70 Nm u mężczyzn, czyli ok. 0,09 ciężaru ciała na metr | [MM] |

## 4. Czego brakowało w grze

Pomiar z 2026-12-25 na tej samej ścianie z klam, 13 m, różnił się tylko układ stopni. Kod z rana:

| | Dobra technika | Pająk |
|---|---|---|
| Najsłabsza noga | 0,93 | **0,30–0,42** |
| Czas | 59–87 s | **52–87 s** |
| Utracona równowaga | nigdy | nigdy |

Nogi się męczyły, ale **nic z tego nie wynikało**. Siła uda zmieniała tylko licznik energii. Na dobrym stopniu nawet pusta noga unosiła ciało z głębokiego kucaka.

## 5. System kosztów

⚪ **Bez punktów karnych.** Gra nie rozpoznaje „pająka" i nie odejmuje mu niczego za styl. Koszt wynika z jednej zasady:

> **Noga niesie tyle, ile słabsze z dwóch ogniw: stopień albo udo,** które trzyma ją zgiętą. Zmęczenie osłabia oba.

Siła uda (`kneeStrength` 0,3) pochodzi z pomiaru [S21], a nie ze strojenia. Z tej jednej zasady wynika cała reszta:

1. **Zgięta noga szybciej się męczy,** bo pracuje bliżej swojej granicy.
2. **Zmęczona i zgięta nie uniesie ciała.** Ciężar przechodzi na ręce, a gdy i one nie mają sił, zaczyna brakować równowagi.
3. **Najpierw widać i czuć ostrzeżenie:** noga żółknie, potem drży. ⚪ Takie drżenie nogi jest dla wspinaczy znajome.
4. **Ratunek jest naturalny:** wyprostuj nogi. Prosta odpoczywa, nawet całkiem zmęczona.

**Siła mięśnia jest granicą, a nie wskazówką dla ciała.** W pierwszej wersji ciało „wiedziało", że zgięta noga jest słaba, i samo przerzucało ciężar na ręce. Pająk wychodził wtedy
**taniej** niż przedtem (nogi 0,95). Teraz nogi niosą ciało tak jak zawsze, dopóki mogą.

**Zgięta ręka nie ma osobnego kosztu.** Sprawdziliśmy to na trzy sposoby:

| Próba | Wynik |
|---|---|
| Łokieć jako granica siły, tak jak udo | zacierał różnice między chwytami, które są już ocenione |
| Sam koszt, siła ręki 0,15 | męczył tam, gdzie gracz ma odpoczywać. Spokojny gracz spadał ze ściany prób |
| Sam koszt, siła ręki 0,2 (tyle wymaga utrzymanie się na jednej ręce zgiętej do 90°) | wyniki takie same jak bez niego |

Zostawianie liczby, która opiera się na szacunku i nic nie zmienia, nie ma sensu. Ręce i tak płacą, gdy słabną nogi, bo przejmują ich ciężar.

### Wynik

Ta sama ściana, 20 m, te same chwyty dla rąk, różnią się tylko stopnie. Energia od 0 do 1.

| | Najsłabsza noga | Najsłabsza ręka | Czas | Koniec |
|---|---|---|---|---|
| **Krawądki, dobra technika** | 0,82 | 0,99 | 97 s | na górze |
| **Krawądki, pająk** | **0,17** | **0,54** | ok. 95–120 s | w 1 z 8 temp spada ok. 2 m przed końcem, na 28 m w 4 z 8 |
| **Krawądki, pająk prostuje nogi w połowie** | 0,26, na końcu już 0,61 | 0,82 | 101 s | na górze |
| **Klamy, dobra technika** | 0,93 | 1,00 | 97 s | na górze |
| **Klamy, pająk** | 0,52 | 0,97 | **77 s** | na górze |

**Wnioski:**

1. **Pająk jest sprintem, a nie błędem, za który się przegrywa.** Na dobrych chwytach jest o 20% szybszy. Płaci połową siły nóg.
2. **Na trudnych chwytach przestaje się opłacać.** Nie jest szybszy, po około 5 metrach nogi mają już tylko połowę sił, a na dłuższej ścianie co drugi raz spada (po 3.14, przedtem już na 18 metrach).
3. **Z błędu da się wrócić.** Po wyprostowaniu nogi odzyskują jedną trzecią sił w 50 sekund, bez zatrzymywania się.
4. **Dobra technika kosztuje tyle co przedtem,** więc nikt nie płaci za to, że ściana go do czegoś zmusza. Na Sprincie najsłabsza noga ma 0,90.

## 6. Który błąd ile kosztuje

| Błąd | Czym płaci gracz | Skąd to się bierze |
|---|---|---|
| Kucanie („pająk") | siły nóg, potem rąk | **nowe:** granica uda |
| Zgięte ręce | nic ponad zwykłą pracę palców | ciało samo unika mocno zgiętych rąk, bo gracz nie steruje łokciem |
| Ciągnięcie rękami, stopy za nisko | siły rąk, upadek | siły na chwytach, było |
| Za duże kroki | ciężar na rękach, upadek | siły na chwytach, było |
| Biodra daleko od ściany | siły rąk | siły na chwytach, było |
| Pośpiech | świeży chwyt trzyma słabiej, znika zapas łaski | [3.4](../plans/etap-3/3.4-tempo-i-zapas-laski.md), było |
| Wahanie z ręką w powietrzu | siły drugiej ręki | [3.1](../plans/etap-3/3.1-zmeczenie.md), było |
| Skakanie bez potrzeby | 40% sił rąk za metr | [3.12](../plans/etap-3/3.12-skok.md), było |
| Za mocne ściskanie | nic | ⚪ Postać sama dobiera siłę chwytu. Gracz tym nie steruje, więc nie ma za co go karać |

## 7. Czego nie wiemy

- **Nie znaleźliśmy badania zmęczenia ud u wspinaczy.** Tempo męczenia nogi to nasze założenie: takie samo jak dla palców.
- **Prawdziwa zgięta ręka męczy biceps** [E23], a nasza nie. Gdyby kiedyś trzeba było to dodać, zacznij od badania Michailova i in. 2017 o wytrzymałości łokcia wspinaczy (znamy je tylko z opisu).
- **Czy koszt jest dobrze wyważony w odczuciu,** pokaże dopiero pad.

## Źródła

[B14]: https://pmc.ncbi.nlm.nih.gov/articles/PMC4327382/
[E25]: https://pmc.ncbi.nlm.nih.gov/articles/PMC13236747/
[E23]: https://www.frontiersin.org/articles/10.3389/fspor.2023.1251089
[M26]: https://www.mdpi.com/2411-5142/11/1/103
[S21]: https://www.frontiersin.org/journals/physiology/articles/10.3389/fphys.2021.767941/full
[T24]: https://www.mdpi.com/2673-7078/4/3/31
[BU12]: https://pubmed.ncbi.nlm.nih.gov/22556396/
[K26]: https://reachmd.com/news/knee-angle-quadriceps-fatigue-critical-torque/2488187/
[MM]: https://experts.mcmaster.ca/display/publication236014
[H]: https://www.theclimbinghangar.com/blog/common-indoor-climbing-mistakes-and-how-to-avoid-them
[SE]: https://sendedition.com/?p=4626
[BB]: https://boulderingboss.com/new-at-bouldering-10-habits-to-avoid/
[HK]: https://us.humankinetics.com/blogs/excerpt/wea-offers-tips-for-proper-climbing-technique
[W]: https://en.wikibooks.org/wiki/Rock_Climbing/Technique

- [B14], [E25], [M26], [S21]: opisane w [dokumencie 03](03-biomechanika.md#źródła)
- [E23] Exel i in. 2023, zwis na chwytotablicy przy trzech kątach łokcia, 17 osób
- [T24] Thompson i in. 2024, 24 zawodników wspinaczki lodowej
- [BU12] 2012, zmęczenie uda powyżej i poniżej progu (ze streszczenia)
- [K26] omówienie badania z 2026 r. o kącie kolana i wytrzymałości uda, 13 osób
- [MM] siła zginaczy łokcia bez treningu i u kulturystów (ze streszczenia)
- [H], [SE], [BB], [HK], [W]: poradniki trenerów
