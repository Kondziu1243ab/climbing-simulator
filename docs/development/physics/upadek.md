# Upadek

Kod: `FallJudge` (kto puszcza i dlaczego), `Balance.ResidualWithout` (próby „a gdyby nie ten kłopot"), `BodyMotion.Fall` (lot).
Decyzje i pomiary: [plan 3.5](../../plans/etap-3/3.5-odpadniecie.md).

**Jedna przyczyna:** równowagi brakuje dłużej, niż pozwala [zapas łaski](sily-i-rownowaga.md#pośpiech). Zmęczenie, zły kąt, śliskie stopy i pośpiech działają tylko przez nią.

## Kolejność

| `ClimberPhase` | Co się dzieje | Jak długo |
|---|---|---|
| `Holding` | postać trzyma się albo traci zapas łaski. Ciało czerwienieje i się trzęsie | ostrzeżenie trwa zwykle 0,5–1,3 s, i to jest prawdziwy czas na ratunek |
| `Slipping` | puściła kończyna, która nie wytrzymała. Reszta jeszcze próbuje | 0,3 s (`lastChance` 0,45 zapasu, który ubywa 1,5 raza szybciej) |
| `Falling` | puszcza wszystko, ciało leci. Wejście gracza już nic nie robi | do nowej próby |

- **Puszcza najbardziej obciążona kończyna, ale tylko gdy jest na granicy** (`Use` od 0,9). Stopa z połową siły stoi pewnie. Gdyby to ona zjechała, gracz szukałby błędu
  w złym miejscu ([C17](../../concerns/2026-12-24-zagadki-zmeczenia.md#c17-zmęczyła-się-prawa-a-odpadła-lewa)). Gdy nikt nie jest na granicy, odpada od razu całe ciało.
- **Puszcza tylko jedna.** Druga taka chwila to już upadek.
- **Ostatnia szansa jest krótka celowo.** Ratuje tego, kto właśnie wracał na chwyt. Dłuższa wygląda źle: ciało opada o pół metra, a stopy dalej stoją.
- **Uratowany** wraca do `Holding`, gdy odzyska 0,05 s zapasu. Wolną kończynę stawia zwykłym ruchem.
- `canFall` i `limbSlips` wyłączają upadek i osobne puszczanie kończyny. Służą do porównań i testów.

## Powód

`FallReport` mówi, która kończyna nie wytrzymała (`Limb`, puste = całe ciało), co ją zerwało (`Reason`) i czasem drugi powód (`Also`).

**Pytamy solver, a nie zgadujemy.** Gdy brakuje równowagi, w każdym kroku liczymy jedną próbę: ile by jej brakowało bez jednego kłopotu, a reszta jest taka sama.
Winny jest ten, bez którego ciało wróciłoby co najmniej w połowie drogi do bezpiecznej równowagi.

| `FallReason` | Co zmieniamy w próbie | Tekst dla gracza |
|---|---|---|
| `BadAngle` | chwyty dłoni obrócone do ręki | chwyt trzyma w inną stronę |
| `Bent` | uda bez granicy siły, liczy się tylko stopień | zgięte nogi nie uniosły ciała |
| `Tired` | wszyscy wypoczęci | zabrakło sił |
| `BadFeet` | stopy na zwykłym stopniu | stopy nie miały oparcia |
| `TooFast` | bez szarpnięcia i świeżych chwytów | ruchy były za szybkie |
| `OffBalance` | ciało 15 cm z boku albo 15–30 cm niżej. Liczy się tylko, gdy żaden z pięciu wyżej nie tłumaczy upadku | biodra były w złym miejscu |
| `WeakHolds` | nic nie pomaga | chwyt był za słaby na ten ciężar |
| `NoHold` | żadna ręka nie trzyma | żadna ręka nie trzymała ściany |
| `ShortJump` | [skok](skok.md#pudło), po którym żadna dłoń nie dosięgła. Bez zapasu łaski, bo nic już nie trzyma | skok był za krótki |

Przy podobnym wyniku wygrywa powód stojący wyżej w tabeli.

## Lot

Ciało spada swobodnie z prędkością, którą miało, a kończyny ciągną się za nim i zachowują swoje długości. Zatrzymuje się na ziemi.
To rozwiązanie tymczasowe: ragdoll dojdzie w [3.6](../../plans/etap-3/3.6-ragdoll.md), a lina i powrót na ścianę w [3.7](../../plans/etap-3/3.7-lina-i-powrot.md).

## Pułapki

- **Długa ostatnia szansa udawała ratunek.** Sędzia brał ją za odzyskany zapas i zrzucał drugą kończynę. Dlatego powrót do `Holding` liczy się od poziomu zaraz po puszczeniu.
- **Kłopot, który zmniejsza brak równowagi z dużego do trochę mniejszego, nie jest powodem.** Liczy się, czy ciało naprawdę by się utrzymało.
- **„Złe miejsce ciała" trzeba sprawdzić w prawdziwych miejscach.** Próba bez żadnych dźwigni tłumaczyła wszystko, także chwyty po prostu za słabe.
