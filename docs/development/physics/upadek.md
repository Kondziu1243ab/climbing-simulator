# Upadek

Kod: `FallJudge` (kto puszcza i dlaczego), `Balance.ResidualWithout` (próby „a gdyby nie ten kłopot"), `BodyMotion.Fall` (lot bez sceny),
`Comeback` (dokąd i kiedy postać wraca), `Rope` (siła liny), `ClimberRagdoll` i `ClimberRope` w `Game` (lot i lina w grze).
Decyzje i pomiary: plany [3.5](../../plans/etap-3/3.5-odpadniecie.md), [3.6](../../plans/etap-3/3.6-ragdoll.md) i [3.7](../../plans/etap-3/3.7-lina-i-powrot.md).

**Jedna przyczyna:** równowagi brakuje dłużej, niż pozwala [zapas łaski](sily-i-rownowaga.md#pośpiech). Zmęczenie, zły kąt, śliskie stopy i pośpiech działają tylko przez nią.

## Kolejność

| `ClimberPhase` | Co się dzieje | Jak długo |
|---|---|---|
| `Holding` | postać trzyma się albo traci zapas łaski. Ciało czerwienieje i się trzęsie | ostrzeżenie trwa zwykle 0,5–1,3 s, i to jest prawdziwy czas na ratunek |
| `Slipping` | puściła kończyna, która nie wytrzymała. Reszta jeszcze próbuje | 0,3 s (`lastChance` 0,45 zapasu, który ubywa 1,5 raza szybciej) |
| `Falling` | puszcza wszystko, ciało leci i zawisa na linie. Wejście gracza już nic nie robi | zawsze 1,3 s (`fallSeconds`) |
| `Returning` | postać sama łapie chwyty: dłoń, druga dłoń, stopa, druga stopa. Dla symulacji stoi na nich od początku tej fazy. Gracz jeszcze nie steruje | zawsze 1,2 s (`returnSeconds`) |

- **Puszcza najbardziej obciążona kończyna, ale tylko gdy jest na granicy** (`Use` od 0,9). Stopa z połową siły stoi pewnie. Gdyby to ona zjechała, gracz szukałby błędu
  w złym miejscu ([C17](../../concerns/2026-12-24-zagadki-zmeczenia.md#c17-zmęczyła-się-prawa-a-odpadła-lewa)). Gdy nikt nie jest na granicy, odpada od razu całe ciało.
- **Puszcza tylko jedna.** Druga taka chwila to już upadek.
- **Ostatnia szansa jest krótka celowo.** Ratuje tego, kto właśnie wracał na chwyt. Dłuższa wygląda źle: ciało opada o pół metra, a stopy dalej stoją.
- **Uratowany** wraca do `Holding`, gdy odzyska 0,05 s zapasu. Wolną kończynę stawia zwykłym ruchem.
- `canFall` i `limbSlips` wyłączają upadek i osobne puszczanie kończyny, a `rope` linę (postać spada wtedy na ziemię i tam zostaje). Służą do porównań i testów.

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
| `OnPurpose` | gracz sam puścił ścianę (`Backspace`, do testów) | ręce puściły na życzenie |

Przy podobnym wyniku wygrywa powód stojący wyżej w tabeli.

## Lot

W grze ciało przejmuje fizyka Unity (`ClimberRagdoll`, [plan 3.6](../../plans/etap-3/3.6-ragdoll.md)). `Climber` daje mu dwie ostatnie pozy, a potem w każdym kroku
odbiera od niego nową. Widok i kamera dalej czytają zwykłą `SkeletonPose`.

| Co | Jak |
|---|---|
| Części | 16, masy z de Leva 1996. Tułów z trzech, więc plecy się zginają (`WaistOff`, `RibsOff`) |
| Start | miejsca z ostatniej pozy, prędkości z różnicy dwóch ostatnich |
| Stawy | łokieć i kolano to zawiasy z granicami z `BodyModel`, reszta to stożki z miękką granicą |
| Mięśnie | słabe sprężyny do pozy z ugiętymi kończynami. Bez nich ciało wygląda jak szmata, a niczego nie zatrzymują |
| Pierwsze 0,3 s (`SettleSeconds`) | mięśnie dopiero się napinają, a stawy rozciągnięte na ścianie wracają do swojej długości |
| Zderzenia | ze ścianą i ziemią. Nie z chwytami i nie między sobą. Warstwa 6, `Ragdoll` |

**Symulacja w `Core` liczy osobno prosty lot** (`BodyMotion.Fall`). Korzystają z niego testy i pomiary bez sceny. W grze nikt go nie widzi.

**Ragdoll niczego nie rozstrzyga.** Fizyka Unity nie jest tak powtarzalna jak solver, więc czas i miejsce powrotu nie mogą od niej zależeć.

## Lina

Miękka sprężyna, która tylko ciągnie (`Rope.Tension`): 25 cm rozciągnięcia pod spokojnie wiszącym ciałem, najwyżej 3,5 ciężaru ciała.
Na ścianie jest samym rysunkiem i nic nie pomaga.

- **Gdzie zatrzymuje:** biodra 1,2–2 m niżej, ale nie bliżej niż 0,65 m od ziemi. Symulacja podaje tę wysokość w chwili upadku (`RopeStop`).
- **Trzy czwarte siły idzie na klatkę,** jak u kogoś, kto trzyma się liny. Ciągnięte za same biodra ciało zawisało głową w dół.
- **Na przewieszeniu lina biegnie przez punkt bliżej postaci** (najwyżej 1 m od niej w poziomie). Ze szczytu ściany ciało odlatywało na kilka metrów, a powrót wyglądał jak rzut.

## Powrót

**Wracamy na ostatni dobry komplet chwytów** (decyzja właściciela z 2026-12-26). `Comeback` pamięta każdy komplet czterech chwytów, na którym postać stała pewnie
(brak równowagi do połowy tolerancji, w ruchu i w spoczynku).

- **Bierze ostatni, który leży co najmniej 1,2 m niżej** od miejsca upadku i od ostatniego kompletu. Biodra znajdują potem lepsze miejsce do 0,2 m wyżej, więc zostaje strata co najmniej metra.
  Gdy takiego nie ma, wraca na start. Wysokość pudła w skoku się nie liczy, tylko chwyty, z których postać skoczyła.
- **Na tych chwytach da się odpocząć** ([3.8](../../plans/etap-3/3.8-plansze-trudne.md)): żadna kończyna nie niesie więcej niż 0,9 progu, od którego siły ubywają (`RestingLoad`, liczone jak dla wypoczętych rąk).
  Jeśli ostatni komplet męczy, `Comeback` szuka niżej, najwyżej 2 m pod miejscem upadku. Gdy odpocząć nie da się nigdzie, bierze komplet najlżejszy dla kończyn.
- **Wyższe komplety zapomina,** więc drugi upadek pod rząd znowu kosztuje wysokość.
- **Każda kończyna ma potem co najmniej 0,2 energii** (`energyAfterFall`), a zapas łaski jest pełny. Reszta zmęczenia zostaje.
- **Postać łapie chwyty sama** (`Regrab`). Ciało buja się dalej z prędkością, którą miało na linie, i podciąga się do ściany. Pierwsza sięga dłoń, która ma bliżej,
  potem druga, na końcu stopy. Na pionie dłonie trzymają po 0,4–0,7 s, stopy po ok. 1 i 1,1 s, a na przewieszeniu dłonie muszą poczekać na ciało (ok. 0,8 s).
- **To tylko obraz.** `Regrab` nic nie rozstrzyga i nie zmienia czasu ani miejsca powrotu. Kończyna, która już trzyma, zostaje na chwycie, kości się nie skracają, a łokcie i kolana omijają ścianę.
- **Bieg trwa dalej.** Zegar nie staje, a meta nie liczy się, dopóki postać nie trzyma się ściany.

## Pułapki

- **Energia po upadku nie może być wysoka.** Przy 0,5 puszczenie się na życzenie dawało siły szybciej niż odpoczynek na klamach (9 s zamiast 15,6 s).
- **Długa ostatnia szansa udawała ratunek.** Sędzia brał ją za odzyskany zapas i zrzucał drugą kończynę. Dlatego powrót do `Holding` liczy się od poziomu zaraz po puszczeniu.
- **Kłopot, który zmniejsza brak równowagi z dużego do trochę mniejszego, nie jest powodem.** Liczy się, czy ciało naprawdę by się utrzymało.
- **„Złe miejsce ciała" trzeba sprawdzić w prawdziwych miejscach.** Próba bez żadnych dźwigni tłumaczyła wszystko, także chwyty po prostu za słabe.
